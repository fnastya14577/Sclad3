namespace SkladControl.Core.Models;
/// <summary>Партия товара с датами поступления и окончания срока годности.</summary>
public class Batch
{
    /// <summary>Уникальный идентификатор партии.</summary>
    public int Id { get; set; }
    /// <summary>Внешний ключ товара.</summary>
    public int ProductId { get; set; }
    /// <summary>Карточка товара.</summary>
    public Product? Product { get; set; }
    /// <summary>Номер партии поставщика или склада.</summary>
    public string BatchNumber { get; set; } = "";
    /// <summary>Первоначальное количество в партии.</summary>
    public int Quantity { get; set; }
    /// <summary>Текущее количество на складе.</summary>
    public int Remaining { get; set; }
    /// <summary>Дата поступления партии.</summary>
    public DateTime ReceiptDate { get; set; } = DateTime.Today;
    /// <summary>Дата окончания срока годности.</summary>
    public DateTime ExpiryDate { get; set; } = DateTime.Today.AddDays(30);
    /// <summary>Закупочная цена партии за единицу.</summary>
    public decimal PurchasePrice { get; set; }
    /// <summary>Текущий статус партии.</summary>
    public string Status { get; set; } = "В норме";
    /// <summary>История списаний по партии.</summary>
    public List<WriteOff> WriteOffs { get; set; } = [];
    /// <summary>Пересчитывает статус партии по сроку годности.</summary>
    /// <param name="today">Дата, относительно которой выполняется проверка.</param>
    /// <param name="warningDays">Количество дней для предупреждения.</param>
    /// <returns>Новое текстовое состояние партии.</returns>
    public void WriteOff(int amount)
    {
        if (amount <= 0 || amount > Remaining) throw new ArgumentOutOfRangeException(nameof(amount));
        Remaining -= amount;
    }
    public string CalculateStatus(DateTime? today = null, int warningDays = 7)
    {
        var current = (today ?? DateTime.Today).Date;
        var daysLeft = (ExpiryDate.Date - current).Days;
        Status = Remaining <= 0 ? "Использована" :
            daysLeft < 0 ? "Просрочено" :
            daysLeft <= warningDays ? "Истекает скоро" : "В норме";
        return Status;
    }
}
