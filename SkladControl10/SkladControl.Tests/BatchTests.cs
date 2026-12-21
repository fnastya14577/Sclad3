using Xunit;
using SkladControl.Core.Models;
using SkladControl.Core.Patterns;
namespace SkladControl.Tests;
/// <summary>Модульные тесты проверки срока годности и паттернов уведомления.</summary>
public class BatchTests
{
    /// <summary>Проверяет, что партия с датой в прошлом становится просроченной.</summary>
    [Fact]
    public void CalculateStatus_WhenExpiryInPast_ReturnsExpired()
    {
        var batch = new Batch { Remaining = 5, ExpiryDate = new DateTime(2026, 1, 1) };
        Assert.Equal("Просрочено", batch.CalculateStatus(new DateTime(2026, 1, 2)));
    }
    /// <summary>Проверяет предупреждение, если срок закончится в течение семи дней.</summary>
    [Fact]
    public void CalculateStatus_WhenExpiryWithinWarningPeriod_ReturnsExpiringSoon()
    {
        var batch = new Batch { Remaining = 2, ExpiryDate = new DateTime(2026, 1, 8) };
        Assert.Equal("Истекает скоро", batch.CalculateStatus(new DateTime(2026, 1, 1)));
    }
    /// <summary>Проверяет отсутствие остатка независимо от даты годности.</summary>
    [Fact]
    public void CalculateStatus_WhenNoRemaining_ReturnsNoStock()
    {
        var batch = new Batch { Remaining = 0, ExpiryDate = new DateTime(2025, 1, 1) };
        Assert.Equal("Использована", batch.CalculateStatus(new DateTime(2026, 1, 1)));
    }
    /// <summary>Проверяет выбор состояния паттерном State.</summary>
    [Fact]
    public void StateContext_ResolvesExpiredState()
    {
        var batch = new Batch { Remaining = 1, ExpiryDate = new DateTime(2026, 1, 1) };
        var state = new BatchStateContext().Resolve(batch, new DateTime(2026, 1, 2));
        Assert.IsType<ExpiredBatchState>(state);
    }
    /// <summary>Проверяет, что Observer получает уведомление.</summary>
    [Fact]
    public void ExpiryNotifier_NotifiesSubscriber()
    {
        var notifier = new ExpiryNotifier();
        var observer = new InMemoryExpiryObserver();
        notifier.Subscribe(observer);
        notifier.Notify(new Batch { BatchNumber = "T-01", Status = "Просрочено", ExpiryDate = new DateTime(2026, 1, 1) });
        Assert.Single(observer.Messages);
        Assert.Contains("T-01", observer.Messages[0]);
    }
}
