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
    private List<Batch> _allBatches = [];
    private readonly InMemoryExpiryObserver _observer = new();
    /// <summary>Создаёт окно и настраивает зависимости приложения.</summary>
    public MainWindow()
    {
        InitializeComponent();
        var services = new ServiceCollection();
        var dbPath = Path.Combine(AppContext.BaseDirectory, "sklad-control.db");
        services.AddDbContext<AppDbContext>(o => o.UseSqlite($"Data Source={dbPath}"));
        services.AddSingleton<ExpiryNotifier>();
        services.AddSingleton<BatchStateContext>();
        services.AddTransient<IExpiryObserver>(_ => _observer);
        services.AddScoped<BatchService>();
        services.AddScoped<InventoryFacade>();
        _provider = services.BuildServiceProvider();
        Loaded += async (_, _) => await RefreshAsync();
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
            var facade = scope.ServiceProvider.GetRequiredService<InventoryFacade>();
            _allBatches = await facade.GetBatchesAsync();
            BatchesGrid.ItemsSource = _allBatches;
            ProductsGrid.ItemsSource = await facade.GetProductsAsync();
            WriteOffsGrid.ItemsSource = await db.WriteOffs.Include(x => x.Batch).OrderByDescending(x => x.Date).ToListAsync();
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
        var term = SearchBox.Text.Trim();
        BatchesGrid.ItemsSource = string.IsNullOrEmpty(term) ? _allBatches :
            _allBatches.Where(x => (x.Product?.Name ?? "").Contains(term, StringComparison.OrdinalIgnoreCase) || x.BatchNumber.Contains(term, StringComparison.OrdinalIgnoreCase)).ToList();
    }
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
            await facade.WriteOffAsync(batch.Id, dialog.Quantity, 1, dialog.Reason);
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
