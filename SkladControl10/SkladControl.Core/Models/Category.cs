namespace SkladControl.Core.Models;
/// <summary>Категория складских товаров.</summary>
public class Category
{
    /// <summary>Уникальный идентификатор категории.</summary>
    public int Id { get; set; }
    /// <summary>Название категории.</summary>
    public string Name { get; set; } = "";
    /// <summary>Описание категории.</summary>
    public string Description { get; set; } = "";
    /// <summary>Указывает на необходимость особых условий хранения.</summary>
    public bool RequiresSpecialConditions { get; set; }
    /// <summary>Товары, относящиеся к категории.</summary>
    public List<Product> Products { get; set; } = [];
}
