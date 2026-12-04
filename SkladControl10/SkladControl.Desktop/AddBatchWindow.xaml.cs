using System.Windows;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SkladControl.Core.Data;
using SkladControl.Core.Models;
using SkladControl.Core.Services;
namespace SkladControl.Desktop;
/// <summary>Диалог добавления партии на склад.</summary>
public partial class AddBatchWindow : Window
{
    private readonly ServiceProvider _provider;
    /// <summary>Создаёт диалог и загружает доступные товары.</summary>
    /// <param name="provider">Контейнер сервисов приложения.</param>
    public AddBatchWindow(ServiceProvider provider)
    {
        InitializeComponent(); _provider = provider;
        Loaded += async (_, _) =>
        {
            try
            {
                using var scope = _provider.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                await db.Database.EnsureCreatedAsync();
                ProductCombo.ItemsSource = await db.Products.OrderBy(x => x.Name).ToListAsync();
                if (ProductCombo.Items.Count > 0) ProductCombo.SelectedIndex = 0;
                ExpiryPicker.SelectedDate = DateTime.Today.AddDays(30);
            }
            catch (Exception ex) { MessageBox.Show(ex.Message); Close(); }
        };
    }
    /// <summary>Проверяет поля и сохраняет новую партию.</summary>
    /// <param name="sender">Источник события.</param>
    /// <param name="e">Аргументы события.</param>
    private async void Save_Click(object sender, RoutedEventArgs e)
    {
        if (ProductCombo.SelectedItem is not Product product) { MessageBox.Show("Выберите товар."); return; }
        if (!int.TryParse(QuantityBox.Text, out var qty) || qty <= 0) { MessageBox.Show("Количество должно быть целым числом больше нуля."); return; }
        if (string.IsNullOrWhiteSpace(BatchNumberBox.Text)) { MessageBox.Show("Укажите номер партии."); return; }
        if (ExpiryPicker.SelectedDate is not DateTime expiry || expiry.Date < DateTime.Today) { MessageBox.Show("Укажите корректный срок годности."); return; }
        if (!decimal.TryParse(PriceBox.Text, out var price) || price < 0) { MessageBox.Show("Проверьте цену."); return; }
        try
        {
            using var scope = _provider.CreateScope();
            var facade = scope.ServiceProvider.GetRequiredService<InventoryFacade>();
            await facade.ReceiveBatchAsync(new Batch { ProductId = product.Id, BatchNumber = BatchNumberBox.Text.Trim(), PurchasePrice = price, Quantity = qty, Remaining = qty, ExpiryDate = expiry, ReceiptDate = DateTime.Today });
            DialogResult = true;
        }
        catch (Exception ex) { MessageBox.Show(ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning); }
    }
    /// <summary>Закрывает диалог без сохранения.</summary>
    /// <param name="sender">Источник события.</param>
    /// <param name="e">Аргументы события.</param>
    private void Cancel_Click(object sender, RoutedEventArgs e) => DialogResult = false;
}
