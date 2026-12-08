using System.IO;
using System.Windows;
using System.Windows.Controls;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SkladControl.Core.Data;
using SkladControl.Core.Models;
using SkladControl.Core.Patterns;
using SkladControl.Core.Services;
namespace SkladControl.Desktop;
/// <summary>Главное окно управления складом.</summary>
public partial class MainWindow : Window
{
    private readonly ServiceProvider _provider;
    private User? _user;
    private List<Batch> _allBatches = [];
    private List<WriteOff> _writeOffs = [];
    private readonly InMemoryExpiryObserver _observer = new();
    /// <summary>Создаёт окно и настраивает зависимости приложения.</summary>
    public MainWindow()
    {
        InitializeComponent();
        var services = new ServiceCollection();
        var dbPath = Path.Combine(AppContext.BaseDirectory, "sklad-control-v2.db");
        services.AddDbContext<AppDbContext>(o => o.UseSqlite($"Data Source={dbPath}"));
        services.AddSingleton<ExpiryNotifier>();
        services.AddSingleton<BatchStateContext>();
        services.AddTransient<IExpiryObserver>(_ => _observer);
        services.AddScoped<BatchService>();
        services.AddScoped<InventoryFacade>();
        _provider = services.BuildServiceProvider();
        Loaded += async (_, _) => { if (!await SignInAsync()) { Close(); return; } await RefreshAsync(); };
    }
    private async Task<bool> SignInAsync()
    {
        using var scope = _provider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await db.Database.EnsureCreatedAsync();
        while (true)
        {
            var login = new LoginWindow { Owner = this };
            if (login.ShowDialog() != true) return false;
            var user = await db.Users.Include(x => x.Role).SingleOrDefaultAsync(x => x.Login == login.Login && x.IsActive);
            if (user != null && Passwords.Verify(login.Password, user.PasswordHash))
            {
                _user = user;
                Title = $"Складской учёт — {user.FullName} ({user.Role?.Name})";
                AdminTab.Visibility = AdminMenu.Visibility = ProductActions.Visibility = user.RoleId == 1 ? Visibility.Visible : Visibility.Collapsed;
                return true;
            }
            MessageBox.Show("Неверный логин или пароль.");
        }
    }
    private async void AddProduct_Click(object sender, RoutedEventArgs e)
    {
        if (_user?.RoleId != 1) return;
        using var scope = _provider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var dialog = new ProductWindow(await db.Categories.ToListAsync()) { Owner = this };
        if (dialog.ShowDialog() != true) return;
        db.Products.Add(dialog.Product!);
        await db.SaveChangesAsync();
        await RefreshAsync();
    }
    /// <summary>Загружает данные из базы и обновляет таблицы.</summary>
    private async Task RefreshAsync()
    {
        try
        {
            using var scope = _provider.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            await db.Database.EnsureCreatedAsync();
            var notifier = scope.ServiceProvider.GetRequiredService<ExpiryNotifier>();
            _observer.Messages.Clear();
            notifier.Subscribe(_observer);
            var facade = scope.ServiceProvider.GetRequiredService<InventoryFacade>();
            _allBatches = await facade.GetBatchesAsync();
            BatchesGrid.ItemsSource = _allBatches;
            ProductsGrid.ItemsSource = await facade.GetProductsAsync();
            _writeOffs = await db.WriteOffs.Include(x => x.Batch).ThenInclude(x => x!.Product).Include(x => x.User).OrderByDescending(x => x.Date).ToListAsync();
            ApplyWriteSearch();
            if (_user?.RoleId == 1) { CategoriesGrid.ItemsSource = await db.Categories.ToListAsync(); UsersGrid.ItemsSource = await db.Users.Include(x => x.Role).ToListAsync(); RolesGrid.ItemsSource = await db.Roles.ToListAsync(); }
            AlertsList.ItemsSource = _observer.Messages.Distinct().ToList();
            var expired = _allBatches.Count(x => x.Status == "Просрочено" && x.Remaining > 0);
            var soon = _allBatches.Count(x => x.Status == "Истекает скоро" && x.Remaining > 0);
            ReportText.Text = $"Товарных позиций: {(await facade.GetProductsAsync()).Count}\nПартий: {_allBatches.Count}\nПросроченных партий: {expired}\nСкоро истекает: {soon}\nОбщая стоимость остатков: {_allBatches.Sum(x => x.Remaining * (x.Product?.Price ?? 0)):N2}";
            StatusText.Text = $"Загружено партий: {_allBatches.Count}. Требуют внимания: {expired + soon}.";
            ApplySearch();
        }
        catch (Exception ex) { MessageBox.Show($"Не удалось загрузить данные: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error); }
    }
    /// <summary>Фильтрует партии по названию товара или номеру партии.</summary>
    private void ApplySearch()
    {
        if (SearchBox == null || BatchesGrid == null) return;
        var term = SearchBox.Text.Trim();
        var status = (StatusFilter?.SelectedItem as ComboBoxItem)?.Content?.ToString();
        BatchesGrid.ItemsSource = _allBatches.Where(x => (string.IsNullOrEmpty(term) || (x.Product?.Name ?? "").Contains(term, StringComparison.OrdinalIgnoreCase) || x.BatchNumber.Contains(term, StringComparison.OrdinalIgnoreCase)) && (status == null || status == "Все" || x.Status == status)).ToList();
    }
    private void Filter_Changed(object sender, SelectionChangedEventArgs e) => ApplySearch();
    private void WriteSearch_Changed(object sender, TextChangedEventArgs e) => ApplyWriteSearch();
    private void ApplyWriteSearch() { if (WriteOffsGrid == null || WriteSearch == null) return; var t = WriteSearch.Text.Trim(); WriteOffsGrid.ItemsSource = _writeOffs.Where(x => string.Join(" ", x.Batch?.Product?.Name, x.Batch?.BatchNumber, x.User?.FullName, x.Reason, x.Comment).Contains(t, StringComparison.OrdinalIgnoreCase)).ToList(); }
    private async void EditProduct_Click(object sender, RoutedEventArgs e) { if (_user?.RoleId != 1 || ProductsGrid.SelectedItem is not Product selected) return; using var scope = _provider.CreateScope(); var db = scope.ServiceProvider.GetRequiredService<AppDbContext>(); var dialog = new ProductWindow(await db.Categories.ToListAsync(), selected) { Owner = this }; if (dialog.ShowDialog() != true) return; dialog.Product!.Id = selected.Id; db.Products.Update(dialog.Product); await db.SaveChangesAsync(); await RefreshAsync(); }
    private void Category_Click(object sender, RoutedEventArgs e) => EditCategory(null);
    private void EditCategory_Click(object sender, RoutedEventArgs e) { if (CategoriesGrid.SelectedItem is Category c) EditCategory(c); }
    private async void EditCategory(Category? selected) { if (_user?.RoleId != 1) return; var d = new AdminEditor("Категория", new[] { "Название", "Описание" }, new[] { selected?.Name ?? "", selected?.Description ?? "" }, "Особые условия", selected?.RequiresSpecialConditions ?? false) { Owner = this }; if (d.ShowDialog() != true) return; using var scope = _provider.CreateScope(); var db = scope.ServiceProvider.GetRequiredService<AppDbContext>(); var c = selected == null ? new Category() : await db.Categories.FindAsync(selected.Id); if (c == null) return; c.Name = d.Values[0]; c.Description = d.Values[1]; c.RequiresSpecialConditions = d.Flag; if (selected == null) db.Categories.Add(c); await db.SaveChangesAsync(); await RefreshAsync(); }
    private async void User_Click(object sender, RoutedEventArgs e) { if (_user?.RoleId != 1) return; var d = new AdminEditor("Новый пользователь", new[] { "ФИО", "Логин", "Пароль" }, new[] { "", "", "" }, "Администратор (иначе кладовщик)", false, true) { Owner = this }; if (d.ShowDialog() != true) return; using var scope = _provider.CreateScope(); var db = scope.ServiceProvider.GetRequiredService<AppDbContext>(); if (await db.Users.AnyAsync(x => x.Login == d.Values[1])) { MessageBox.Show("Логин уже занят."); return; } db.Users.Add(new User { FullName = d.Values[0], Login = d.Values[1], PasswordHash = Passwords.Hash(d.Values[2]), RoleId = d.Flag ? 1 : 2 }); await db.SaveChangesAsync(); await RefreshAsync(); }
    private void Backup_Click(object sender, RoutedEventArgs e) { if (_user?.RoleId != 1) return; var d = new Microsoft.Win32.SaveFileDialog { Filter = "SQLite (*.db)|*.db", FileName = "sklad-backup.db" }; if (d.ShowDialog() != true) return; try { using var scope = _provider.CreateScope(); var db = scope.ServiceProvider.GetRequiredService<AppDbContext>(); using var source = new Microsoft.Data.Sqlite.SqliteConnection(db.Database.GetConnectionString()); using var target = new Microsoft.Data.Sqlite.SqliteConnection(new Microsoft.Data.Sqlite.SqliteConnectionStringBuilder { DataSource = d.FileName }.ToString()); source.Open(); target.Open(); source.BackupDatabase(target); MessageBox.Show("Резервная копия сохранена."); } catch (Exception ex) { MessageBox.Show(ex.Message); } }
    /// <summary>Обработчик изменения поисковой строки.</summary>
    private void Search_Changed(object sender, TextChangedEventArgs e) => ApplySearch();
    /// <summary>Обновляет данные по нажатию команды меню или кнопки.</summary>
    private async void Refresh_Click(object sender, RoutedEventArgs e) => await RefreshAsync();
    /// <summary>Открывает диалог приёмки новой партии.</summary>
    private async void AddBatch_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new AddBatchWindow(_provider) { Owner = this };
        if (dialog.ShowDialog() == true) await RefreshAsync();
    }
    /// <summary>Оформляет списание выбранной партии.</summary>
    private async void WriteOff_Click(object sender, RoutedEventArgs e)
    {
        if (BatchesGrid.SelectedItem is not Batch batch) { MessageBox.Show("Выберите партию."); return; }
        var dialog = new WriteOffWindow(batch) { Owner = this };
        if (dialog.ShowDialog() != true) return;
        try
        {
            using var scope = _provider.CreateScope();
            var facade = scope.ServiceProvider.GetRequiredService<InventoryFacade>();
            await facade.WriteOffAsync(batch.Id, dialog.Quantity, _user!.Id, dialog.Reason);
            await RefreshAsync();
            MessageBox.Show("Списание успешно зарегистрировано.");
        }
        catch (Exception ex) { MessageBox.Show(ex.Message, "Ошибка списания", MessageBoxButton.OK, MessageBoxImage.Warning); }
    }
    /// <summary>Сохраняет сформированный отчёт в текстовый файл.</summary>
    private void SaveReport_Click(object sender, RoutedEventArgs e)
    {
        var path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "Отчёт_склад.txt");
        File.WriteAllText(path, ReportText.Text);
        MessageBox.Show($"Отчёт сохранён: {path}");
    }
    /// <summary>Показывает сведения о курсовом проекте.</summary>
    private void About_Click(object sender, RoutedEventArgs e) =>
        MessageBox.Show("Система складского учёта и контроля сроков годности\nКурсовой проект\nИсполнитель: Федорова Анастасия Евгеньевна\nГруппа: 3пк1", "О программе");
    /// <summary>Закрывает главное окно.</summary>
    private void Exit_Click(object sender, RoutedEventArgs e) => Close();
    /// <summary>Освобождает контейнер зависимостей при закрытии окна.</summary>
    protected override void OnClosed(EventArgs e) { _provider.Dispose(); base.OnClosed(e); }
}
