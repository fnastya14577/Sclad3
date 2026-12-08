namespace SkladControl.Core.Models;
/// <summary>Документ регистрации списания части партии.</summary>
public class WriteOff
{
    /// <summary>Уникальный идентификатор списания.</summary>
    public int Id { get; set; }
    /// <summary>Внешний ключ партии.</summary>
    public int BatchId { get; set; }
    /// <summary>Партия, по которой оформлено списание.</summary>
    public Batch? Batch { get; set; }
    /// <summary>Идентификатор пользователя, оформившего списание.</summary>
    public int UserId { get; set; }
    public User? User { get; set; }
    /// <summary>Количество списанного товара.</summary>
    public int Quantity { get; set; }
    /// <summary>Дата и время операции.</summary>
    public DateTime Date { get; set; } = DateTime.Now;
    /// <summary>Причина списания.</summary>
    public string Reason { get; set; } = "";
    /// <summary>Комментарий к операции.</summary>
    public string Comment { get; set; } = "";
}
