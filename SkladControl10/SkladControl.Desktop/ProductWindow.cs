using System.Windows;
using System.Windows.Controls;
using SkladControl.Core.Models;
namespace SkladControl.Desktop;
public class ProductWindow : Window
{
    public Product? Product { get; private set; }
    public ProductWindow(List<Category> categories, Product? existing = null)
    {
        Title = existing == null ? "Новый товар" : "Редактирование товара"; Width = 420; SizeToContent = SizeToContent.Height; WindowStartupLocation = WindowStartupLocation.CenterOwner;
        var panel = new StackPanel { Margin = new Thickness(20) };
        TextBox Field(string label, string value = "") { panel.Children.Add(new TextBlock { Text = label }); var box = new TextBox { Text = value }; panel.Children.Add(box); return box; }
        var name = Field("Название", existing?.Name ?? ""); var unit = Field("Единица", existing?.Unit ?? "шт."); var manufacturer = Field("Производитель", existing?.Manufacturer ?? ""); var price = Field("Цена", existing?.Price.ToString() ?? "0"); var days = Field("Минимальный срок, дней", existing?.MinShelfLifeDays.ToString() ?? "1"); var barcode = Field("Штрихкод", existing?.Barcode ?? ""); var description = Field("Описание", existing?.Description ?? "");
        var category = new ComboBox { ItemsSource = categories, DisplayMemberPath = "Name", SelectedIndex = existing == null ? 0 : categories.FindIndex(c => c.Id == existing.CategoryId) }; panel.Children.Add(category);
        var save = new Button { Content = "Сохранить" }; panel.Children.Add(save);
        save.Click += (_, _) => { if (string.IsNullOrWhiteSpace(name.Text) || category.SelectedItem is not Category c || !decimal.TryParse(price.Text, out var p) || p < 0 || !int.TryParse(days.Text, out var d) || d < 0) { MessageBox.Show("Проверьте данные."); return; } Product = new Product { Name = name.Text.Trim(), CategoryId = c.Id, Unit = unit.Text, Manufacturer = manufacturer.Text, Price = p, MinShelfLifeDays = d, Barcode = barcode.Text, Description = description.Text }; DialogResult = true; }; Content = panel;
    }
}
