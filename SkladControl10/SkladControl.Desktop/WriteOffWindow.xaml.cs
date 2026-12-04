using System.Windows;
using SkladControl.Core.Models;
namespace SkladControl.Desktop;
/// <summary>Диалог ввода параметров списания.</summary>
public partial class WriteOffWindow : Window
{
    /// <summary>Количество, подтверждённое пользователем.</summary>
    public int Quantity { get; private set; }
    /// <summary>Причина списания, подтверждённая пользователем.</summary>
    public string Reason { get; private set; } = "";
    /// <summary>Создаёт диалог для выбранной партии.</summary>
    /// <param name="batch">Партия, из которой списывается товар.</param>
    public WriteOffWindow(Batch batch)
    {
        InitializeComponent();
        BatchInfo.Text = $"Партия: {batch.BatchNumber}; товар: {batch.Product?.Name}; доступно: {batch.Remaining}";
    }
    /// <summary>Проверяет введённое количество и подтверждает операцию.</summary>
    /// <param name="sender">Источник события.</param>
    /// <param name="e">Аргументы события.</param>
    private void Save_Click(object sender, RoutedEventArgs e)
    {
        if (!int.TryParse(QuantityBox.Text, out var value) || value <= 0) { MessageBox.Show("Введите положительное целое количество."); return; }
        Quantity = value;
        Reason = (ReasonCombo.SelectedItem as System.Windows.Controls.ComboBoxItem)?.Content?.ToString() ?? "Другое";
        DialogResult = true;
    }
    /// <summary>Отменяет операцию списания.</summary>
    /// <param name="sender">Источник события.</param>
    /// <param name="e">Аргументы события.</param>
    private void Cancel_Click(object sender, RoutedEventArgs e) => DialogResult = false;
}
