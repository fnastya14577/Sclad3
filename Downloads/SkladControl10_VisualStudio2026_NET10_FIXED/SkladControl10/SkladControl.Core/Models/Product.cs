namespace SkladControl.Core.Models;
/// <summary>Карточка товара складского учёта.</summary>
public class Product
{
    /// <summary>Уникальный идентификатор товара.</summary>
    public int Id { get; set; }
    /// <summary>Наименование товара.</summary>
    public string Name { get; set; } = "";
    /// <summary>Внешний ключ категории.</summary>
    public int CategoryId { get; set; }
    /// <summary>Категория товара.</summary>
    public Category? Category { get; set; }
    /// <summary>Единица измерения.</summary>
    public string Unit { get; set; } = "шт.";
    /// <summary>Производитель товара.</summary>
    public string Manufacturer { get; set; } = "";
    /// <summary>Минимальный допустимый срок годности в днях.</summary>
    public int MinShelfLifeDays { get; set; } = 1;
    /// <summary>Цена единицы товара.</summary>
    public decimal Price { get; set; }
    /// <summary>Штрихкод товара.</summary>
    public string Barcode { get; set; } = "";
    /// <summary>Дополнительное описание товара.</summary>
    public string Description { get; set; } = "";
    /// <summary>Партии данного товара.</summary>
    public List<Batch> Batches { get; set; } = [];
}
