using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using SkladControl.Core.Models;
namespace SkladControl.Desktop;
public partial class LoginWindow : Window
{
    private readonly Func<string,string,User?> authenticate;
    public User? AuthenticatedUser { get; private set; }
    public LoginWindow(Func<string,string,User?> authenticate)
    {
        this.authenticate = authenticate;
        InitializeComponent();
        Loaded += (_, _) => LoginBox.Focus();
    }
    private void ShowPassword_Click(object sender, RoutedEventArgs e)
    {
        if (ShowPassword.IsChecked == true) { VisiblePassword.Text = SecretBox.Password; SecretBox.Visibility = Visibility.Collapsed; VisiblePassword.Visibility = Visibility.Visible; }
        else { SecretBox.Password = VisiblePassword.Text; VisiblePassword.Visibility = Visibility.Collapsed; SecretBox.Visibility = Visibility.Visible; }
    }
    private void SignIn_Click(object sender, RoutedEventArgs e)
    {
        var name = LoginBox.Text.Trim();
        var password = ShowPassword.IsChecked == true ? VisiblePassword.Text : SecretBox.Password;
        if (name.Length == 0 || password.Length == 0) { ErrorText.Text = "Введите логин и пароль."; return; }
        try { AuthenticatedUser = authenticate(name,password); }
        catch (Exception) { ErrorText.Text = "Не удалось выполнить вход. Проверьте базу данных."; return; }
        if (AuthenticatedUser == null) { ErrorText.Text = "Неверный логин или пароль."; return; }
        DialogResult = true;
    }
    private void Forgot_Click(object sender, RoutedEventArgs e) => MessageBox.Show(this, "Для восстановления доступа обратитесь к администратору склада.\n\nДля новой учебной базы: admin или keeper, пароль 123.", "Восстановление доступа", MessageBoxButton.OK, MessageBoxImage.Information);
}
