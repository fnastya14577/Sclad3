using System.Windows;
using System.Windows.Controls;
namespace SkladControl.Desktop;
/// <summary>Универсальный диалог ввода полей справочника.</summary>
public sealed class EntryDialog : Window
{
    private readonly List<Control> fields = [];
    /// <summary>Возвращает значения полей.</summary>
    public string[] Values => fields.Select(x => x is PasswordBox p ? p.Password : ((TextBox)x).Text.Trim()).ToArray();
    /// <summary>Создаёт форму ввода.</summary>
    /// <param name="title">Заголовок.</param>
    /// <param name="items">Подписи и исходные значения.</param>
    public EntryDialog(string title, params (string Label, string Value)[] items)
    {
        Title = title; Width = 440; SizeToContent = SizeToContent.Height; WindowStartupLocation = WindowStartupLocation.CenterOwner;
        var panel = new StackPanel { Margin = new Thickness(18) }; Content = panel;
        foreach (var item in items)
        {
            panel.Children.Add(new TextBlock { Text = item.Label, Margin = new Thickness(0, 5, 0, 2) });
            Control field = item.Label == "Пароль" ? new PasswordBox() : new TextBox { Text = item.Value };
            fields.Add(field); panel.Children.Add(field);
        }
        var ok = new Button { Content = "Подтвердить", IsDefault = true, Margin = new Thickness(0, 12, 0, 0) }; ok.Click += (_, _) => DialogResult = true; panel.Children.Add(ok);
        panel.Children.Add(new Button { Content = "Отмена", IsCancel = true });
    }
}
