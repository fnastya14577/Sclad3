using Xunit;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using SkladControl.Core.Data;
using SkladControl.Core.Models;
using SkladControl.Core.Patterns;
using SkladControl.Core.Services;
namespace SkladControl.Tests;
/// <summary>Проверки бизнес-правил операции списания.</summary>
public class WriteOffServiceTests
{
    /// <summary>Создаёт временную SQLite-базу для изолированного теста.</summary>
    private static (SqliteConnection Connection, AppDbContext Context, BatchService Service) CreateContext()
    {
        var connection = new SqliteConnection("Data Source=:memory:");
        connection.Open();
        var options = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(connection).Options;
        var db = new AppDbContext(options);
        db.Database.EnsureCreated();
        db.Categories.Add(new Category { Id = 1, Name = "Тест" });
        db.Products.Add(new Product { Id = 1, Name = "Товар", CategoryId = 1, Price = 10 });
        db.Batches.Add(new Batch { Id = 1, ProductId = 1, BatchNumber = "B-1", Quantity = 10, Remaining = 10, ExpiryDate = DateTime.Today.AddDays(20) });
        db.SaveChanges();
        return (connection, db, new BatchService(db, new ExpiryNotifier(), new BatchStateContext()));
    }
    /// <summary>Проверяет уменьшение остатка после корректного списания.</summary>
    [Fact]
    public async Task WriteOffAsync_ValidQuantity_DecreasesRemaining()
    {
        var (connection, db, service) = CreateContext();
        using (connection)
        using (db)
        {
            await service.WriteOffAsync(1, 3, 1, "Порча");
            Assert.Equal(7, await db.Batches.Where(x => x.Id == 1).Select(x => x.Remaining).SingleAsync());
            Assert.Equal(1, await db.WriteOffs.CountAsync());
        }
    }
    /// <summary>Проверяет запрет списания количества больше остатка.</summary>
    [Fact]
    public async Task WriteOffAsync_TooMuchQuantity_Throws()
    {
        var (connection, db, service) = CreateContext();
        using (connection)
        using (db)
            await Assert.ThrowsAsync<InvalidOperationException>(() => service.WriteOffAsync(1, 11, 1, "Порча"));
    }
    /// <summary>Проверяет запрет нулевого количества.</summary>
    [Fact]
    public async Task WriteOffAsync_ZeroQuantity_Throws()
    {
        var (connection, db, service) = CreateContext();
        using (connection)
        using (db)
            await Assert.ThrowsAsync<ArgumentException>(() => service.WriteOffAsync(1, 0, 1, "Порча"));
    }
}
