using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SkladControl.Core.Data;
using SkladControl.Core.Models;
namespace SkladControl.Desktop;
public partial class MainWindow
{
    private List<Product> _products = [];
    private void ApplyProductSearch()
    {
        if (ProductSearch == null || ProductCategory == null || ProductsGrid == null) return;
        var previous = ProductCategory.SelectedItem as string;
        var categories = new[] { "Все категории" }.Concat(_products.Select(p => p.Category?.Name ?? "").Where(x => x != "").Distinct().OrderBy(x => x)).ToList();
        if (ProductCategory.ItemsSource is not List<string> old || !old.SequenceEqual(categories))
        {
            ProductCategory.ItemsSource = categories;
            ProductCategory.SelectedItem = categories.Contains(previous ?? "") ? previous : categories[0];
        }
        var category = ProductCategory.SelectedItem as string;
        ProductsGrid.ItemsSource = _products.Where(p => p.Name.Contains(ProductSearch.Text.Trim(), StringComparison.OrdinalIgnoreCase) && (category == null || category == "Все категории" || p.Category?.Name == category)).ToList();
    }
    private void ProductSearch_Changed(object sender, TextChangedEventArgs e) => ApplyProductSearch();
    private void ProductCategory_Changed(object sender, SelectionChangedEventArgs e) => ApplyProductSearch();
    private async void DeleteProduct_Click(object sender, RoutedEventArgs e)
    {
        if (_user?.RoleId != 1 || ProductsGrid.SelectedItem is not Product p) return;
        if (MessageBox.Show("Удалить товар?", "Подтверждение", MessageBoxButton.YesNo) != MessageBoxResult.Yes) return;
        try {
            using var scope = _provider.CreateScope(); var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            if (await db.Batches.AnyAsync(b => b.ProductId == p.Id)) { MessageBox.Show("Нельзя удалить товар с историей партий."); return; }
            var item = await db.Products.FindAsync(p.Id); if (item == null) return;
            db.Products.Remove(item); await db.SaveChangesAsync(); await RefreshAsync();
        } catch (Exception ex) { MessageBox.Show(ex.Message); }
    }
    private sealed record Movement(DateTime Дата, string Операция, string Товар, string Партия, int Количество, string Сотрудник, string Причина);
    private List<Movement> Movements() => _allBatches.Select(b => new Movement(b.ReceiptDate,"Приёмка",b.Product?.Name ?? "",b.BatchNumber,b.Quantity,"Не фиксируется","Поступление"))
        .Concat(_writeOffs.Select(w => new Movement(w.Date,"Списание",w.Batch?.Product?.Name ?? "",w.Batch?.BatchNumber ?? "",-w.Quantity,w.User?.FullName ?? "",w.Reason))).OrderByDescending(m => m.Дата).ToList();
    private void UpdateMovement() => MovementGrid.ItemsSource = Movements();
    private async void SaveReport_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new Microsoft.Win32.SaveFileDialog { Filter="Текстовый отчёт (*.txt)|*.txt", FileName="Отчёт_склад.txt" };
        if (dialog.ShowDialog() != true) return;
        try {
            await RefreshAsync();
            var sb = new StringBuilder().AppendLine($"Отчёт на {DateTime.Now:g}").AppendLine(ReportText.Text).AppendLine("\nОСТАТКИ ПО ТОВАРАМ");
            foreach(var p in _products) sb.AppendLine($"{p.Name}: {_allBatches.Where(b=>b.ProductId==p.Id).Sum(b=>b.Remaining)} {p.Unit}");
            foreach(var status in new[]{"Истекает скоро","Просрочено"}) { sb.AppendLine("\n"+status); foreach(var b in _allBatches.Where(b=>b.Status==status && b.Remaining>0)) sb.AppendLine($"{b.Product?.Name}; {b.BatchNumber}; {b.ExpiryDate:d}; остаток {b.Remaining}"); }
            sb.AppendLine("\nИСТОРИЯ ДВИЖЕНИЯ"); foreach(var m in Movements()) sb.AppendLine($"{m.Дата:g}; {m.Операция}; {m.Товар}; {m.Партия}; {m.Количество}; {m.Сотрудник}; {m.Причина}");
            await File.WriteAllTextAsync(dialog.FileName,sb.ToString(),new UTF8Encoding(true)); MessageBox.Show("Отчёт сохранён.");
        } catch(Exception ex) { MessageBox.Show(ex.Message); }
    }
    private async void EditUser_Click(object sender, RoutedEventArgs e)
    {
        if (_user?.RoleId != 1 || UsersGrid.SelectedItem is not User selected) return;
        var dialog = new AdminEditor("Редактирование пользователя",new[]{"ФИО","Логин"},new[]{selected.FullName,selected.Login},"Администратор",selected.RoleId==1){Owner=this};
        if(dialog.ShowDialog()!=true) return;
        if(string.IsNullOrWhiteSpace(dialog.Values[1])) { MessageBox.Show("Укажите логин."); return; }
        if(selected.Id==_user.Id && !dialog.Flag) { MessageBox.Show("Нельзя изменить собственную роль."); return; }
        try { using var scope=_provider.CreateScope(); var db=scope.ServiceProvider.GetRequiredService<AppDbContext>();
            if(await db.Users.AnyAsync(u=>u.Id!=selected.Id && u.Login==dialog.Values[1])) { MessageBox.Show("Логин занят."); return; }
            var u=await db.Users.FindAsync(selected.Id); if(u==null)return; u.FullName=dialog.Values[0]; u.Login=dialog.Values[1]; u.RoleId=dialog.Flag?1:2; await db.SaveChangesAsync(); await RefreshAsync();
        } catch(Exception ex){MessageBox.Show(ex.Message);}
    }
    private async void ToggleUser_Click(object sender, RoutedEventArgs e)
    {
        if(_user?.RoleId!=1 || UsersGrid.SelectedItem is not User selected)return;
        if(selected.Id==_user.Id){MessageBox.Show("Нельзя отключить свою учётную запись.");return;}
        try { using var scope=_provider.CreateScope(); var db=scope.ServiceProvider.GetRequiredService<AppDbContext>(); var u=await db.Users.FindAsync(selected.Id); if(u==null)return; u.IsActive=!u.IsActive; await db.SaveChangesAsync(); await RefreshAsync(); } catch(Exception ex){MessageBox.Show(ex.Message);}
    }
    private async void Backup_Click(object sender, RoutedEventArgs e)
    {
        if(_user?.RoleId!=1)return;
        var dialog=new Microsoft.Win32.SaveFileDialog{Filter="Резервная копия SQL Server (*.bak)|*.bak",FileName=$"SkladControlDB_{DateTime.Now:yyyyMMdd_HHmmss}.bak"};
        if(dialog.ShowDialog()!=true)return;
        if(File.Exists(dialog.FileName)){MessageBox.Show("Выберите новое имя файла.");return;}
        try { using var scope=_provider.CreateScope(); var db=scope.ServiceProvider.GetRequiredService<AppDbContext>();
            await db.Database.OpenConnectionAsync(); await using var cmd=db.Database.GetDbConnection().CreateCommand();
            cmd.CommandText="BACKUP DATABASE [SkladControlDB] TO DISK = @path WITH COPY_ONLY, CHECKSUM"; cmd.CommandTimeout=120;
            var param=cmd.CreateParameter(); param.ParameterName="@path";param.Value=dialog.FileName;cmd.Parameters.Add(param);await cmd.ExecuteNonQueryAsync();MessageBox.Show("Резервная копия создана.");
        } catch(Exception ex){MessageBox.Show("Ошибка резервного копирования: "+ex.Message);}
    }
}
