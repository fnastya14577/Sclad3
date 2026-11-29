namespace SkladControl.Core.Models;
/// <summary>Роль определяет уровень доступа пользователя.</summary>
public class Role
{
    /// <summary>Уникальный идентификатор роли.</summary>
    public int Id { get; set; }
    /// <summary>Название роли.</summary>
    public string Name { get; set; } = "";
    /// <summary>Описание полномочий роли.</summary>
    public string Description { get; set; } = "";
    /// <summary>Числовой уровень доступа.</summary>
    public int AccessLevel { get; set; }
    /// <summary>Пользователи, которым назначена роль.</summary>
    public List<User> Users { get; set; } = [];
}
