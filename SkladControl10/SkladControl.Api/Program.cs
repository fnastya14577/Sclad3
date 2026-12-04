using Microsoft.EntityFrameworkCore;
using SkladControl.Core.Data;
using SkladControl.Core.Models;
using SkladControl.Core.Patterns;
using SkladControl.Core.Services;
var builder = WebApplication.CreateBuilder(args);
var dbFile = Passwords.DatabasePath();
builder.Services.AddDbContext<AppDbContext>(o => o.UseSqlite($"Data Source={dbFile}"));
builder.Services.AddSingleton<ExpiryNotifier>();
builder.Services.AddSingleton<BatchStateContext>();
builder.Services.AddScoped<BatchService>();
builder.Services.AddScoped<InventoryFacade>();
builder.Services.AddOpenApi();
builder.Services.ConfigureHttpJsonOptions(o => o.SerializerOptions.ReferenceHandler = System.Text.Json.Serialization.ReferenceHandler.IgnoreCycles);

var app = builder.Build();

app.Use(async (context, next) => {
    if (!context.Request.Path.StartsWithSegments("/api")) { await next(context); return; }
    var header = context.Request.Headers.Authorization.ToString();
    if (header.StartsWith("Basic ", StringComparison.OrdinalIgnoreCase))
    {
        try
        {
            var parts = System.Text.Encoding.UTF8.GetString(Convert.FromBase64String(header[6..])).Split(':', 2);
            var db = context.RequestServices.GetRequiredService<AppDbContext>();
            var user = await db.Users.AsNoTracking().SingleOrDefaultAsync(x => x.Login == parts[0] && x.IsActive);
            if (parts.Length == 2 && user != null && Passwords.Verify(parts[1], user.PasswordHash)) { context.Items["UserId"] = user.Id; await next(context); return; }
        }
        catch (FormatException) { }
    }
    context.Response.StatusCode = 401; context.Response.Headers.WWWAuthenticate = "Basic realm=\"SkladControl\"";
});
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
app.MapPost("/api/batches", async (ReceiveRequest request, InventoryFacade facade) =>
{
    var batch = new Batch { ProductId = request.ProductId, BatchNumber = request.BatchNumber, Quantity = request.Quantity, ExpiryDate = request.ExpiryDate, PurchasePrice = request.PurchasePrice };
    try { return Results.Created($"/api/batches/{(await facade.ReceiveBatchAsync(batch)).Id}", batch); }
    catch (ArgumentException ex) { return Results.BadRequest(new { error = ex.Message }); }
});
app.MapPost("/api/batches/{id:int}/writeoffs", async (int id, WriteOffRequest request, InventoryFacade facade, HttpContext context) =>
{
    try { var result = await facade.WriteOffAsync(id, request.Quantity, (int)context.Items["UserId"]!, request.Reason); return Results.Ok(result); }
    catch (KeyNotFoundException ex) { return Results.NotFound(new { error = ex.Message }); }
    catch (Exception ex) when (ex is ArgumentException or InvalidOperationException) { return Results.BadRequest(new { error = ex.Message }); }
});
app.MapGet("/api/writeoffs", async (BatchService service) => Results.Ok(await service.GetWriteOffsAsync()));
app.Run();
/// <summary>Модель входных данных API для регистрации списания.</summary>
/// <param name="Quantity">Количество для списания.</param>
/// <param name="Reason">Причина списания.</param>
public record WriteOffRequest(int Quantity, string Reason);

/// <summary>Входные данные приёмки.</summary>
/// <param name="ProductId">Идентификатор товара.</param>
/// <param name="BatchNumber">Номер партии.</param>
/// <param name="Quantity">Количество.</param>
/// <param name="ExpiryDate">Срок годности.</param>
/// <param name="PurchasePrice">Закупочная цена.</param>
public record ReceiveRequest(int ProductId, string BatchNumber, int Quantity, DateTime ExpiryDate, decimal PurchasePrice);
