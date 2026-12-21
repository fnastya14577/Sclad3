namespace SkladControl.Core.Models;
/// <summary>Пользователь складской информационной системы.</summary>
public class User
{
    /// <summary>Уникальный идентификатор пользователя.</summary>
    public int Id { get; set; }
    /// <summary>Фамилия, имя и отчество пользователя.</summary>
    public string FullName { get; set; } = "";
    /// <summary>Уникальное имя для входа.</summary>
    public string Login { get; set; } = "";
    /// <summary>Хеш пароля, не содержащий исходный пароль.</summary>
    public string PasswordHash { get; set; } = "";
    /// <summary>Внешний ключ роли.</summary>
    public int RoleId { get; set; }
    /// <summary>Навигационное свойство роли.</summary>
    public Role? Role { get; set; }
    /// <summary>Признак активности учётной записи.</summary>
    public bool IsActive { get; set; } = true;
    /// <summary>Дата создания учётной записи.</summary>
    public DateTime CreatedAt { get; set; } = DateTime.Now;
}
