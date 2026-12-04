using Microsoft.EntityFrameworkCore;
using SkladControl.Core.Models;
namespace SkladControl.Core.Data;
/// <summary>Контекст Entity Framework Core для базы складского учёта.</summary>
public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    /// <summary>Набор ролей.</summary>
    public DbSet<Role> Roles => Set<Role>();
    /// <summary>Набор пользователей.</summary>
    public DbSet<User> Users => Set<User>();
    /// <summary>Набор категорий.</summary>
    public DbSet<Category> Categories => Set<Category>();
    /// <summary>Набор товаров.</summary>
    public DbSet<Product> Products => Set<Product>();
    /// <summary>Набор партий.</summary>
    public DbSet<Batch> Batches => Set<Batch>();
    /// <summary>Набор документов списания.</summary>
    public DbSet<WriteOff> WriteOffs => Set<WriteOff>();
    /// <summary>Настраивает связи и ограничения таблиц.</summary>
    /// <param name="modelBuilder">Построитель модели EF Core.</param>
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.Entity<WriteOff>().HasOne<User>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<Batch>().Property(x => x.Remaining).IsConcurrencyToken();
        modelBuilder.Entity<Product>().HasMany(x => x.Batches).WithOne(x => x.Product).HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<User>().HasIndex(x => x.Login).IsUnique();
        modelBuilder.Entity<Product>().Property(x => x.Price).HasPrecision(10, 2);
        modelBuilder.Entity<Batch>().Property(x => x.PurchasePrice).HasPrecision(10, 2);
        modelBuilder.Entity<Role>().HasData(
            new Role { Id = 1, Name = "Администратор", Description = "Полный доступ", AccessLevel = 2 },
            new Role { Id = 2, Name = "Кладовщик", Description = "Учёт партий и списаний", AccessLevel = 1 });
        modelBuilder.Entity<User>().HasData(new User
        {
            Id = 1,
            FullName = "Администратор системы",
            Login = "admin",
            PasswordHash = Passwords.Hash("Admin123!", "seed-admin-2026"),
            RoleId = 1,
            IsActive = true,
            CreatedAt = new DateTime(2026, 1, 1)
        });
        modelBuilder.Entity<User>().HasData(new User { Id = 2, FullName = "Кладовщик", Login = "keeper", PasswordHash = Passwords.Hash("Keeper123!", "seed-keeper-2026"), RoleId = 2, CreatedAt = new DateTime(2026, 1, 1) });
        modelBuilder.Entity<Category>().HasData(
            new Category { Id = 1, Name = "Продукты питания", Description = "Пищевые продукты" },
            new Category { Id = 2, Name = "Лекарства", Description = "Медицинские товары", RequiresSpecialConditions = true });
        modelBuilder.Entity<Product>().HasData(
            new Product { Id = 1, Name = "Молоко", CategoryId = 1, Unit = "л", Manufacturer = "Учебный пример", MinShelfLifeDays = 1, Price = 80 },
            new Product { Id = 2, Name = "Парацетамол", CategoryId = 2, Unit = "уп.", Manufacturer = "Учебный пример", MinShelfLifeDays = 1, Price = 150 });
        modelBuilder.Entity<Batch>().HasData(
            new Batch { Id = 1, ProductId = 1, BatchNumber = "МОЛ-001", Quantity = 10, Remaining = 10, ReceiptDate = new DateTime(2026, 1, 1), ExpiryDate = new DateTime(2026, 12, 31), PurchasePrice = 70, Status = "В норме" },
            new Batch { Id = 2, ProductId = 2, BatchNumber = "ПАР-002", Quantity = 50, Remaining = 50, ReceiptDate = new DateTime(2026, 1, 1), ExpiryDate = new DateTime(2027, 12, 31), PurchasePrice = 120, Status = "В норме" });
    }
}
