using Microsoft.EntityFrameworkCore;
using SkladControl.Core.Data;
using SkladControl.Core.Models;
using SkladControl.Core.Patterns;
namespace SkladControl.Core.Services;
/// <summary>Бизнес-сервис операций над партиями и списаниями.</summary>
public class BatchService(AppDbContext db, ExpiryNotifier notifier, BatchStateContext stateContext)
{
    /// <summary>Возвращает партии вместе с карточками товаров.</summary>
    /// <returns>Список партий.</returns>
    /// <param name="cancellationToken">Токен отмены операции.</param>
    public async Task<List<Batch>> GetBatchesAsync(CancellationToken cancellationToken = default)
    {
        var batches = await db.Batches.Include(x => x.Product).OrderBy(x => x.ExpiryDate).ToListAsync(cancellationToken);
        foreach (var batch in batches)
        {
            stateContext.Apply(batch, DateTime.Today, Math.Max(7, batch.Product?.MinShelfLifeDays ?? 0));
            if (batch.Remaining > 0 && batch.Status != "В норме") notifier.Notify(batch);
        }
        await db.SaveChangesAsync(cancellationToken);
        return batches;
    }
    /// <summary>Принимает новую партию на склад.</summary>
    /// <param name="batch">Данные новой партии.</param>
    /// <param name="cancellationToken">Токен отмены операции.</param>
    /// <returns>Созданная партия.</returns>
    public async Task<Batch> AddBatchAsync(Batch batch, CancellationToken cancellationToken = default)
    {
        if (batch.ProductId <= 0 || !await db.Products.AnyAsync(p => p.Id == batch.ProductId, cancellationToken))
            throw new ArgumentException("Выберите существующий товар.");
        batch.Product = await db.Products.FindAsync(new object[] { batch.ProductId }, cancellationToken);
        if (string.IsNullOrWhiteSpace(batch.BatchNumber) || batch.BatchNumber.Length > 50) throw new ArgumentException("Укажите номер партии.");
        if (batch.Quantity <= 0) throw new ArgumentException("Количество должно быть больше нуля.");
        if (batch.ExpiryDate.Date < DateTime.Today) throw new ArgumentException("Срок годности не может быть в прошлом при приёмке.");
        if (batch.PurchasePrice < 0) throw new ArgumentException("Цена не может быть отрицательной.");
        batch.Remaining = batch.Quantity;
        batch.ReceiptDate = DateTime.Today;
        stateContext.Apply(batch, DateTime.Today, Math.Max(7, batch.Product?.MinShelfLifeDays ?? 0));
        db.Batches.Add(batch);
        await db.SaveChangesAsync(cancellationToken);
        return batch;
    }
    /// <summary>Оформляет списание и уменьшает остаток партии в одной транзакции.</summary>
    /// <param name="batchId">Идентификатор партии.</param>
    /// <param name="amount">Количество для списания.</param>
    /// <param name="userId">Идентификатор пользователя.</param>
    /// <param name="reason">Причина списания.</param>
    /// <param name="cancellationToken">Токен отмены операции.</param>
    /// <returns>Созданный документ списания.</returns>
    public async Task<WriteOff> WriteOffAsync(int batchId, int amount, int userId, string reason, CancellationToken cancellationToken = default)
    {
        if (amount <= 0) throw new ArgumentException("Количество должно быть больше нуля.");
        if (string.IsNullOrWhiteSpace(reason) || reason.Trim().Length > 200) throw new ArgumentException("Укажите причину списания (до 200 символов).");
        if (!await db.Users.AnyAsync(x => x.Id == userId && x.IsActive, cancellationToken)) throw new ArgumentException("Пользователь не найден.");
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var batch = await db.Batches.Include(x => x.Product).FirstOrDefaultAsync(x => x.Id == batchId, cancellationToken)
            ?? throw new KeyNotFoundException("Партия не найдена.");
        if (batch.Remaining < amount) throw new InvalidOperationException($"Недостаточно товара. Остаток: {batch.Remaining}.");
        batch.Remaining -= amount;
        stateContext.Apply(batch, DateTime.Today, Math.Max(7, batch.Product?.MinShelfLifeDays ?? 0));
        var writeOff = new WriteOff { BatchId = batchId, UserId = userId, Quantity = amount, Reason = reason.Trim(), Date = DateTime.Now };
        db.WriteOffs.Add(writeOff);
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return writeOff;
    }
    /// <summary>Возвращает историю списаний.</summary>
    /// <returns>Списания с данными партий.</returns>
    /// <param name="cancellationToken">Токен отмены операции.</param>
    public Task<List<WriteOff>> GetWriteOffsAsync(CancellationToken cancellationToken = default) =>
        db.WriteOffs.Include(x => x.Batch).ThenInclude(x => x!.Product).OrderByDescending(x => x.Date).ToListAsync(cancellationToken);
}
