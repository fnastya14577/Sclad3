using Microsoft.EntityFrameworkCore;
using SkladControl.Core.Data;
using SkladControl.Core.Models;
using SkladControl.Core.Patterns;
using SkladControl.Core.Services;
var builder = WebApplication.CreateBuilder(args);
var dbFile = Path.Combine(builder.Environment.ContentRootPath, "sklad-control.db");
builder.Services.AddDbContext<AppDbContext>(o => o.UseSqlServer(WarehouseConnection.Value));
builder.Services.AddSingleton<ExpiryNotifier>();
builder.Services.AddSingleton<BatchStateContext>();
builder.Services.AddScoped<BatchService>();
builder.Services.AddScoped<InventoryFacade>();
builder.Services.AddOpenApi();
builder.Services.AddCors(options => options.AddDefaultPolicy(policy =>
    policy.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod()));
var app = builder.Build();
app.UseCors();
app.MapOpenApi();
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await db.Database.EnsureCreatedAsync();
}
app.MapGet("/", () => Results.Ok(new { name = "SkladControl API", version = "1.0", docs = "/openapi/v1.json" }));
app.MapGet("/api/categories", async (InventoryFacade facade) => Results.Ok(await facade.GetCategoriesAsync()));
app.MapGet("/api/products", async (InventoryFacade facade) => Results.Ok(await facade.GetProductsAsync()));
app.MapGet("/api/batches", async (InventoryFacade facade) => Results.Ok(await facade.GetBatchesAsync()));
app.MapPost("/api/batches", async (Batch batch, InventoryFacade facade) =>
{
    try { return Results.Created($"/api/batches/{(await facade.ReceiveBatchAsync(batch)).Id}", batch); }
    catch (ArgumentException ex) { return Results.BadRequest(new { error = ex.Message }); }
});
app.MapPost("/api/batches/{id:int}/writeoffs", async (int id, WriteOffRequest request, InventoryFacade facade) =>
{
    try { var result = await facade.WriteOffAsync(id, request.Quantity, request.UserId, request.Reason); return Results.Ok(result); }
    catch (KeyNotFoundException ex) { return Results.NotFound(new { error = ex.Message }); }
    catch (Exception ex) when (ex is ArgumentException or InvalidOperationException) { return Results.BadRequest(new { error = ex.Message }); }
});
app.MapGet("/api/writeoffs", async (BatchService service) => Results.Ok(await service.GetWriteOffsAsync()));
app.Run();
/// <summary>Модель входных данных API для регистрации списания.</summary>
/// <param name="Quantity">Количество для списания.</param>
/// <param name="UserId">Идентификатор пользователя.</param>
/// <param name="Reason">Причина списания.</param>
public record WriteOffRequest(int Quantity, int UserId, string Reason);
