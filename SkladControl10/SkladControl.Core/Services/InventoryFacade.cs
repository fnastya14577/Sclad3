using Microsoft.EntityFrameworkCore;
using SkladControl.Core.Data;
using SkladControl.Core.Models;
using SkladControl.Core.Patterns;
namespace SkladControl.Core.Services;
/// <summary>Фасад предоставляет единый упрощённый интерфейс складских операций (паттерн Facade).</summary>
public class InventoryFacade(AppDbContext db, BatchService batches)
{
    /// <summary>Создаёт базу данных и применяет начальную схему.</summary>
    public Task InitializeAsync() => db.Database.EnsureCreatedAsync();
    /// <summary>Возвращает категории для интерфейса выбора.</summary>
    /// <param name="token">Токен отмены операции.</param>
    public Task<List<Category>> GetCategoriesAsync(CancellationToken token = default) =>
        db.Categories.OrderBy(x => x.Name).ToListAsync(token);
    /// <summary>Возвращает товары с категориями.</summary>
    public Task<List<Product>> GetProductsAsync(CancellationToken token = default) =>
        db.Products.Include(x => x.Category).OrderBy(x => x.Name).ToListAsync(token);
    /// <summary>Возвращает партии и одновременно проверяет сроки годности.</summary>
    public Task<List<Batch>> GetBatchesAsync(CancellationToken token = default) => batches.GetBatchesAsync(token);
    /// <summary>Принимает товарную партию.</summary>
    /// <param name="batch">Параметры принимаемой партии.</param>
    /// <param name="token">Токен отмены.</param>
    public Task<Batch> ReceiveBatchAsync(Batch batch, CancellationToken token = default) => batches.AddBatchAsync(batch, token);
    /// <summary>Оформляет списание товара.</summary>
    /// <param name="batchId">Идентификатор партии.</param>
    /// <param name="quantity">Списываемое количество.</param>
    /// <param name="userId">Идентификатор пользователя.</param>
    /// <param name="reason">Причина операции.</param>
    /// <param name="token">Токен отмены.</param>
    public Task<WriteOff> WriteOffAsync(int batchId, int quantity, int userId, string reason, CancellationToken token = default) =>
        batches.WriteOffAsync(batchId, quantity, userId, reason, token);
    /// <summary>Возвращает список уведомлений, сформированных проверкой партий.</summary>
    /// <param name="observer">Наблюдатель, хранящий сообщения.</param>
    public IReadOnlyList<string> GetAlerts(InMemoryExpiryObserver observer) => observer.Messages;
}
