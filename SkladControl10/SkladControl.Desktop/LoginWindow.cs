using System.Windows;
using System.Windows.Controls;
namespace SkladControl.Desktop;
public class LoginWindow : Window
{
    private readonly TextBox login = new();
    private readonly PasswordBox password = new();
    public string Login => login.Text.Trim();
    public string Password => password.Password;
    public LoginWindow()
    {
        Title = "Вход в систему"; Width = 360; Height = 240; WindowStartupLocation = WindowStartupLocation.CenterOwner;
        var panel = new StackPanel { Margin = new Thickness(20) };
        panel.Children.Add(new TextBlock { Text = "Логин" }); panel.Children.Add(login);
        panel.Children.Add(new TextBlock { Text = "Пароль" }); panel.Children.Add(password);
        var button = new Button { Content = "Войти", IsDefault = true }; button.Click += (_, _) => DialogResult = true; panel.Children.Add(button); Content = panel;
    }
}
