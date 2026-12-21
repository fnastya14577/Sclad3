using SkladControl.Core.Models;
namespace SkladControl.Core.Patterns;
/// <summary>Наблюдатель получает уведомления об изменении состояния партий.</summary>
public interface IExpiryObserver
{
    /// <summary>Обрабатывает событие о партии, требующей внимания.</summary>
    /// <param name="batch">Проверенная партия товара.</param>
    void OnExpiryAlert(Batch batch);
}
/// <summary>Субъект паттерна Observer хранит подписчиков и рассылает уведомления.</summary>
public sealed class ExpiryNotifier
{
    private readonly List<IExpiryObserver> _observers = [];
    /// <summary>Подписывает наблюдателя на события.</summary>
    /// <param name="observer">Объект-подписчик.</param>
    public void Subscribe(IExpiryObserver observer) { if (!_observers.Contains(observer)) _observers.Add(observer); }
    /// <summary>Отписывает наблюдателя от событий.</summary>
    /// <param name="observer">Объект-подписчик.</param>
    public void Unsubscribe(IExpiryObserver observer) => _observers.Remove(observer);
    /// <summary>Уведомляет всех подписчиков о проблемной партии.</summary>
    /// <param name="batch">Партия с истекающим или истёкшим сроком.</param>
    public void Notify(Batch batch) { foreach (var observer in _observers.ToArray()) observer.OnExpiryAlert(batch); }
}
/// <summary>Наблюдатель, сохраняющий уведомления в памяти приложения.</summary>
public sealed class InMemoryExpiryObserver : IExpiryObserver
{
    /// <summary>Список текстов уведомлений.</summary>
    public List<string> Messages { get; } = [];
    /// <summary>Добавляет сообщение о проблемной партии.</summary>
    /// <param name="batch">Партия, вызвавшая уведомление.</param>
    public void OnExpiryAlert(Batch batch) =>
        Messages.Add($"Партия {batch.BatchNumber}: {batch.Status}, годен до {batch.ExpiryDate:dd.MM.yyyy}");
}
