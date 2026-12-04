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
    private List<Product> _products = [];
    private List<Batch> _allBatches = [];
    private readonly InMemoryExpiryObserver _observer = new();
    /// <summary>Создаёт окно и настраивает зависимости приложения.</summary>
    public MainWindow()
    {
        InitializeComponent();
        var services = new ServiceCollection();
        var dbPath = Passwords.DatabasePath();
        services.AddDbContext<AppDbContext>(o => o.UseSqlite($"Data Source={dbPath}"));
        services.AddSingleton<ExpiryNotifier>();
        services.AddSingleton<BatchStateContext>();
        services.AddTransient<IExpiryObserver>(_ => _observer);
        services.AddScoped<BatchService>();
        services.AddScoped<InventoryFacade>();
        _provider = services.BuildServiceProvider();
        Loaded += async (_, _) => { if (await LoginAsync()) await RefreshAsync(); else Close(); };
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
            notifier.Subscribe(_observer);
            _observer.Messages.Clear();
            var facade = scope.ServiceProvider.GetRequiredService<InventoryFacade>();
            _allBatches = await facade.GetBatchesAsync();
            BatchesGrid.ItemsSource = _allBatches;
            _products = await facade.GetProductsAsync();
            ProductsGrid.ItemsSource = _products;
            WriteOffsGrid.ItemsSource = await db.WriteOffs.Include(x => x.Batch).OrderByDescending(x => x.Date).ToListAsync();
            AlertsList.ItemsSource = _observer.Messages.Distinct().ToList();
            var expired = _allBatches.Count(x => x.Status == "Просрочено" && x.Remaining > 0);
            var soon = _allBatches.Count(x => x.Status == "Истекает скоро" && x.Remaining > 0);
            ReportText.Text = $"Товарных позиций: {(await facade.GetProductsAsync()).Count}\nПартий: {_allBatches.Count}\nПросроченных партий: {expired}\nСкоро истекает: {soon}\nОбщая стоимость остатков: {_allBatches.Sum(x => x.Remaining * (x.Product?.Price ?? 0)):N2}";
            ReportText.Text += "\n\nОстатки по товарам:\n" + string.Join("\n", _products.Select(p => $"{p.Name}: {_allBatches.Where(b => b.ProductId == p.Id).Sum(b => b.Remaining)} {p.Unit}")) + "\n\nКритические партии:\n" + string.Join("\n", _observer.Messages) + "\n\nИстория движения:\n" + string.Join("\n", _allBatches.Select(b => $"{b.ReceiptDate:d}: приход {b.BatchNumber}, {b.Quantity}")) + "\n" + string.Join("\n", (await db.WriteOffs.OrderBy(x => x.Date).ToListAsync()).Select(w => $"{w.Date:g}: расход партии {w.BatchId}, {w.Quantity}, {w.Reason}"));
            StatusText.Text = $"Загружено партий: {_allBatches.Count}. Требуют внимания: {expired + soon}.";
            ApplySearch();
        }
        catch (Exception ex) { MessageBox.Show($"Не удалось загрузить данные: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error); }
    }
    /// <summary>Фильтрует партии по названию товара или номеру партии.</summary>
    private void ApplySearch()
    {
        var term = SearchBox?.Text.Trim() ?? "";
        if (BatchesGrid == null || StatusFilter == null) return;
        var status = (StatusFilter.SelectedItem as ComboBoxItem)?.Content?.ToString();
        BatchesGrid.ItemsSource = _allBatches.Where(x => (string.IsNullOrEmpty(term) || (x.Product?.Name ?? "").Contains(term, StringComparison.OrdinalIgnoreCase) || x.BatchNumber.Contains(term, StringComparison.OrdinalIgnoreCase) || x.ExpiryDate.ToString("dd.MM.yyyy").Contains(term)) && (status == null || status == "Все" || x.Status == status)).ToList();
        if (ProductsGrid != null) ProductsGrid.ItemsSource = _products.Where(x => x.Name.Contains(term, StringComparison.OrdinalIgnoreCase) || (x.Category?.Name ?? "").Contains(term, StringComparison.OrdinalIgnoreCase)).ToList();
    }
    /// <summary>Обработчик изменения поисковой строки.</summary>
    /// <param name="sender">Источник события.</param>
    /// <param name="e">Аргументы события.</param>
    private void Search_Changed(object sender, TextChangedEventArgs e) => ApplySearch();
    /// <summary>Обновляет данные по нажатию команды меню или кнопки.</summary>
    private async void Refresh_Click(object sender, RoutedEventArgs e) => await RefreshAsync();
    /// <summary>Открывает диалог приёмки новой партии.</summary>
    /// <param name="sender">Источник события.</param>
    private async void AddBatch_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new AddBatchWindow(_provider) { Owner = this };
        if (dialog.ShowDialog() == true) await RefreshAsync();
    }
    /// <summary>Оформляет списание выбранной партии.</summary>
    /// <param name="sender">Источник события.</param>
    /// <param name="e">Аргументы события.</param>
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
    /// <param name="sender">Источник события.</param>
    /// <param name="e">Аргументы события.</param>
    private void SaveReport_Click(object sender, RoutedEventArgs e)
    {
        var path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "Отчёт_склад.txt");
        try { File.WriteAllText(path, ReportText.Text); } catch (Exception ex) { MessageBox.Show(ex.Message); return; }
        MessageBox.Show($"Отчёт сохранён: {path}");
    }
    /// <summary>Показывает сведения о курсовом проекте.</summary>
    /// <param name="sender">Источник события.</param>
    /// <param name="e">Аргументы события.</param>
    private void About_Click(object sender, RoutedEventArgs e) =>
        MessageBox.Show("Система складского учёта и контроля сроков годности\nКурсовой проект\nИсполнитель: Федорова\n.NET 10 / WPF / EF Core / SQLite / ASP.NET Core API", "О программе");
    /// <summary>Закрывает главное окно.</summary>
    /// <param name="sender">Источник события.</param>
    /// <param name="e">Аргументы события.</param>
    private void Exit_Click(object sender, RoutedEventArgs e) => Close();
    /// <summary>Освобождает контейнер зависимостей при закрытии окна.</summary>
    protected override void OnClosed(EventArgs e) { _provider.Dispose(); base.OnClosed(e); }

    /// <summary>Проверяет учётные данные и назначает роль.</summary>
    private async Task<bool> LoginAsync()
    {
        try
        {
            using var scope = _provider.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            await db.Database.EnsureCreatedAsync();
            while (true)
            {
                var dialog = new EntryDialog("Вход в систему", ("Логин", ""), ("Пароль", "")) { Owner = this };
                if (dialog.ShowDialog() != true) return false;
                var v = dialog.Values;
                var user = await db.Users.AsNoTracking().SingleOrDefaultAsync(x => x.Login == v[0] && x.IsActive);
                if (user != null && Passwords.Verify(v[1], user.PasswordHash)) { _user = user; AdminMenu.IsEnabled = user.RoleId == 1; Title += " — " + user.FullName; return true; }
                MessageBox.Show("Неверный логин или пароль.");
            }
        }
        catch (Exception ex) { MessageBox.Show(ex.Message); return false; }
    }
    /// <summary>Применяет фильтр статуса.</summary>
    /// <param name="sender">Источник события.</param>
    /// <param name="e">Аргументы события.</param>
    private void Filter_Click(object sender, SelectionChangedEventArgs e) => ApplySearch();
    /// <summary>Добавляет или редактирует карточку товара.</summary>
    private async void Product_Click(object sender, RoutedEventArgs e)
    {
        if (_user?.RoleId != 1) return;
        try
        {
            using var scope = _provider.CreateScope(); var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var selected = (sender as MenuItem)?.Tag?.ToString() == "edit" ? ProductsGrid.SelectedItem as Product : null;
            if ((sender as MenuItem)?.Tag?.ToString() == "edit" && selected == null) { MessageBox.Show("Выберите товар на вкладке Товары."); return; }
            var p = selected == null ? new Product() : await db.Products.FindAsync(selected.Id) ?? throw new InvalidOperationException("Товар не найден.");
            var cats = await db.Categories.ToListAsync();
            var d = new EntryDialog("Карточка товара", ("Название", p.Name), ("Категория ID: " + string.Join(", ", cats.Select(c => $"{c.Id} — {c.Name}")), p.CategoryId.ToString()), ("Единица", p.Unit), ("Производитель", p.Manufacturer), ("Минимум дней", p.MinShelfLifeDays.ToString()), ("Цена", p.Price.ToString()), ("Штрихкод", p.Barcode), ("Описание", p.Description)) { Owner = this };
            if (d.ShowDialog() != true) return; var v = d.Values;
            if (string.IsNullOrWhiteSpace(v[0]) || v[0].Length > 255 || !int.TryParse(v[1], out var cat) || !cats.Any(c => c.Id == cat) || string.IsNullOrWhiteSpace(v[2]) || !int.TryParse(v[4], out var days) || days < 0 || !decimal.TryParse(v[5], out var price) || price < 0 || v[2].Length > 25 || v[3].Length > 100 || v[6].Length > 50 || v[7].Length > 500) throw new ArgumentException("Проверьте название, категорию, единицу, срок и цену.");
            p.Name = v[0]; p.CategoryId = cat; p.Unit = v[2]; p.Manufacturer = v[3]; p.MinShelfLifeDays = days; p.Price = price; p.Barcode = v[6]; p.Description = v[7];
            if (selected == null) db.Products.Add(p); await db.SaveChangesAsync(); await RefreshAsync();
        }
        catch (Exception ex) { MessageBox.Show(ex.Message); }
    }
    /// <summary>Удаляет товар без истории партий.</summary>
    /// <param name="sender">Источник события.</param>
    /// <param name="e">Аргументы события.</param>
    private async void DeleteProduct_Click(object sender, RoutedEventArgs e)
    {
        if (_user?.RoleId != 1 || ProductsGrid.SelectedItem is not Product p) return;
        if (MessageBox.Show("Удалить товар?", "Подтверждение", MessageBoxButton.YesNo) != MessageBoxResult.Yes) return;
        try { using var scope = _provider.CreateScope(); var db = scope.ServiceProvider.GetRequiredService<AppDbContext>(); if (await db.Batches.AnyAsync(b => b.ProductId == p.Id)) throw new InvalidOperationException("Нельзя удалить товар с историей партий."); db.Products.Remove(await db.Products.FindAsync(p.Id) ?? throw new InvalidOperationException("Товар не найден.")); await db.SaveChangesAsync(); await RefreshAsync(); } catch (Exception ex) { MessageBox.Show(ex.Message); }
    }
    /// <summary>Регистрирует нового пользователя.</summary>
    /// <param name="sender">Источник события.</param>
    /// <param name="e">Аргументы события.</param>
    private async void User_Click(object sender, RoutedEventArgs e)
    {
        if (_user?.RoleId != 1) return;
        var d = new EntryDialog("Новый пользователь", ("ФИО", ""), ("Логин", ""), ("Пароль", ""), ("Роль: 1 администратор, 2 кладовщик", "2")) { Owner = this }; if (d.ShowDialog() != true) return; var v = d.Values;
        try { if (v[0].Length == 0 || v[0].Length > 255 || v[1].Length == 0 || v[1].Length > 50 || v[2].Length < 8 || !int.TryParse(v[3], out var role) || role is not (1 or 2)) throw new ArgumentException("Заполните поля; пароль от 8 символов."); using var scope = _provider.CreateScope(); var db = scope.ServiceProvider.GetRequiredService<AppDbContext>(); db.Users.Add(new User { FullName = v[0], Login = v[1], PasswordHash = Passwords.Hash(v[2]), RoleId = role }); await db.SaveChangesAsync(); MessageBox.Show("Пользователь создан."); } catch (Exception ex) { MessageBox.Show(ex.Message); }
    }
    /// <summary>Сохраняет согласованную резервную копию SQLite.</summary>
    /// <param name="sender">Источник события.</param>
    /// <param name="e">Аргументы события.</param>
    private void Backup_Click(object sender, RoutedEventArgs e)
    {
        if (_user?.RoleId != 1) return;
        var d = new Microsoft.Win32.SaveFileDialog { Filter = "SQLite (*.db)|*.db", FileName = "sklad-backup.db" }; if (d.ShowDialog() != true) return;
        try { if (Path.GetFullPath(d.FileName) == Path.GetFullPath(Passwords.DatabasePath())) throw new ArgumentException("Выберите другой файл."); using var source = new Microsoft.Data.Sqlite.SqliteConnection(new Microsoft.Data.Sqlite.SqliteConnectionStringBuilder { DataSource = Passwords.DatabasePath() }.ToString()); using var target = new Microsoft.Data.Sqlite.SqliteConnection(new Microsoft.Data.Sqlite.SqliteConnectionStringBuilder { DataSource = d.FileName }.ToString()); source.Open(); target.Open(); source.BackupDatabase(target); MessageBox.Show("Копия сохранена."); } catch (Exception ex) { MessageBox.Show(ex.Message); }
    }
}
