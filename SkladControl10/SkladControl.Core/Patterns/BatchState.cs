using SkladControl.Core.Models;
namespace SkladControl.Core.Patterns;
/// <summary>Контракт паттерна State для определения поведения статуса партии.</summary>
public interface IBatchState
{
    /// <summary>Возвращает отображаемое имя состояния.</summary>
    string Name { get; }
    /// <summary>Проверяет и назначает состояние партии.</summary>
    /// <param name="batch">Партия для проверки.</param>
    /// <param name="today">Текущая дата.</param>
    void Apply(Batch batch, DateTime today);
}
/// <summary>Состояние партии с действующим сроком годности.</summary>
public sealed class NormalBatchState : IBatchState
{
    /// <summary>Название состояния.</summary>
    public string Name => "В норме";
    /// <summary>Назначает состояние партии.</summary>
    /// <param name="batch">Партия для проверки.</param>
    /// <param name="today">Текущая дата.</param>
    public void Apply(Batch batch, DateTime today) => batch.Status = batch.Remaining <= 0 ? "Использована" : "В норме";
}
/// <summary>Состояние партии, срок которой скоро закончится.</summary>
public sealed class ExpiringBatchState : IBatchState
{
    /// <summary>Название состояния.</summary>
    public string Name => "Истекает скоро";
    /// <summary>Назначает состояние партии.</summary>
    /// <param name="batch">Партия для проверки.</param>
    /// <param name="today">Текущая дата.</param>
    public void Apply(Batch batch, DateTime today) => batch.Status = batch.Remaining <= 0 ? "Использована" : Name;
}
/// <summary>Состояние партии с истёкшим сроком годности.</summary>
public sealed class ExpiredBatchState : IBatchState
{
    /// <summary>Название состояния.</summary>
    public string Name => "Просрочено";
    /// <summary>Назначает состояние партии.</summary>
    /// <param name="batch">Партия для проверки.</param>
    /// <param name="today">Текущая дата.</param>
    public void Apply(Batch batch, DateTime today) => batch.Status = batch.Remaining <= 0 ? "Использована" : Name;
}
/// <summary>Контекст паттерна State, выбирающий состояние партии.</summary>
public sealed class BatchStateContext
{
    /// <summary>Определяет состояние по сроку годности и остатку.</summary>
    /// <param name="batch">Проверяемая партия.</param>
    /// <param name="today">Дата проверки.</param>
    /// <param name="warningDays">Порог предупреждения в днях.</param>
    /// <returns>Объект состояния партии.</returns>
    public IBatchState Resolve(Batch batch, DateTime today, int warningDays = 7)
    {
        if (batch.Remaining <= 0) return new NormalBatchState();
        var days = (batch.ExpiryDate.Date - today.Date).Days;
        if (days < 0) return new ExpiredBatchState();
        if (days <= warningDays) return new ExpiringBatchState();
        return new NormalBatchState();
    }
    /// <summary>Применяет вычисленное состояние к партии.</summary>
    /// <param name="batch">Проверяемая партия.</param>
    /// <param name="today">Дата проверки.</param>
    /// <param name="warningDays">Порог предупреждения в днях.</param>
    public void Apply(Batch batch, DateTime today, int warningDays = 7) =>
        Resolve(batch, today, warningDays).Apply(batch, today);
}
