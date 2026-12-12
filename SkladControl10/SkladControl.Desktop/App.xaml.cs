using System.Windows;
using System.IO;
using Microsoft.EntityFrameworkCore;
using SkladControl.Core.Data;
namespace SkladControl.Desktop;
public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        try
        {
            var path = Path.Combine(AppContext.BaseDirectory, "sklad-control-v2.db");
            var options = new DbContextOptionsBuilder<AppDbContext>().UseSqlite($"Data Source={path}").Options;
            using var db = new AppDbContext(options);
            db.Database.EnsureCreated();
            // Обновляем только неизменённые исходные демонстрационные пароли.
            var demo1 = db.Users.SingleOrDefault(u => u.Id == 1 && u.Login == "admin" && u.PasswordHash == "3Pw7Mkle/l2OJjuC9uYzRA==:BP9WZm4aYHbHOEWQ1jLIgeFuMSFJbkwBmr9pJr8hGYk=");
            if (demo1 != null) demo1.PasswordHash = "3Pw7Mkle/l2OJjuC9uYzRA==:2nAVOeS+o+/iDGYzwLrqLfggdHPa8ODMn52SSn+QzRU=";
            var demo2 = db.Users.SingleOrDefault(u => u.Id == 2 && u.Login == "keeper" && u.PasswordHash == "Kt3M4IDKtj+b+xroUDerdQ==:3Bya2DZ0GOk/9g0lOisDeInfYMxRXndxRqWuxwTVkFI=");
            if (demo2 != null) demo2.PasswordHash = "Kt3M4IDKtj+b+xroUDerdQ==:wtnB//Pp6VyoHvL74BhHHATL9D5NgQt0q6ipn+z7SMc=";
            db.SaveChanges();
            var login = new LoginWindow((name, password) =>
            {
                var user = db.Users.AsNoTracking().Include(u => u.Role).SingleOrDefault(u => u.Login == name && u.IsActive);
                return user != null && Passwords.Verify(password, user.PasswordHash) ? user : null;
            });
            if (login.ShowDialog() != true || login.AuthenticatedUser == null) { Shutdown(); return; }
            var main = new MainWindow(login.AuthenticatedUser);
            MainWindow = main;
            ShutdownMode = ShutdownMode.OnMainWindowClose;
            main.Show();
        }
        catch (Exception ex) { MessageBox.Show(ex.Message, "Ошибка запуска"); Shutdown(); }
    }
}
