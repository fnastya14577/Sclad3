using System.Security.Cryptography;
using System.Text;
namespace SkladControl.Core.Data;
/// <summary>Хеширование паролей и общий путь локальной базы.</summary>
public static class Passwords
{
    /// <summary>Создаёт хеш с солью.</summary>
    /// <param name="password">Пароль.</param>
    /// <param name="salt">Соль; при отсутствии создаётся случайно.</param>
    public static string Hash(string password, string? salt = null)
    {
        salt ??= Convert.ToHexString(RandomNumberGenerator.GetBytes(16));
        return salt + ":" + Convert.ToHexString(Rfc2898DeriveBytes.Pbkdf2(password, Encoding.UTF8.GetBytes(salt), 100000, HashAlgorithmName.SHA256, 32));
    }
    /// <summary>Проверяет пароль.</summary>
    /// <param name="password">Введённый пароль.</param>
    /// <param name="hash">Сохранённый хеш.</param>
    public static bool Verify(string password, string hash) => hash.Contains(':') && CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(Hash(password, hash.Split(':')[0])), Encoding.UTF8.GetBytes(hash));
    /// <summary>Возвращает общий путь базы API и WPF.</summary>
    public static string DatabasePath()
    {
        var dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "SkladControl10-v2");
        Directory.CreateDirectory(dir);
        return Path.Combine(dir, "sklad-control.db");
    }
}
