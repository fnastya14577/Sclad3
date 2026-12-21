using Microsoft.EntityFrameworkCore;
using SkladControl.Core.Data;
using SkladControl.Core.Models;
using SkladControl.Core.Patterns;
using SkladControl.Core.Services;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddDbContext<AppDbContext>(o => o.UseSqlServer(WarehouseConnection.Value));
builder.Services.AddSingleton<ExpiryNotifier>();
builder.Services.AddSingleton<BatchStateContext>();
builder.Services.AddScoped<BatchService>();
builder.Services.AddScoped<InventoryFacade>();
builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();

var app = builder.Build();
app.UseExceptionHandler();

// Документация и интерактивная проверка API в режиме разработки.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/openapi/v1.json", "SkladControl API v1");
        options.RoutePrefix = "swagger";
        options.DocumentTitle = "SkladControl API";
    });
}

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await db.Database.EnsureCreatedAsync();
}

app.MapGet("/", () => app.Environment.IsDevelopment()
    ? Results.Redirect("/swagger/index.html")
    : Results.Ok(new { name = "SkladControl API", version = "1.0" }))
    .ExcludeFromDescription();

app.MapGet("/api/categories", async (InventoryFacade facade) =>
    Results.Ok((await facade.GetCategoriesAsync()).Select(CategoryResponse.From).ToArray()))
    .WithTags("Категории")
    .WithSummary("Список категорий")
    .Produces<CategoryResponse[]>();

app.MapGet("/api/products", async (InventoryFacade facade) =>
    Results.Ok((await facade.GetProductsAsync()).Select(ProductResponse.From).ToArray()))
    .WithTags("Товары")
    .WithSummary("Список товаров")
    .Produces<ProductResponse[]>();

app.MapGet("/api/batches", async (InventoryFacade facade) =>
    Results.Ok((await facade.GetBatchesAsync()).Select(BatchResponse.From).ToArray()))
    .WithTags("Партии")
    .WithSummary("Список партий с остатками и сроками годности")
    .Produces<BatchResponse[]>();

app.MapGet("/api/batches/{id:int}", async (int id, InventoryFacade facade) =>
{
    var batch = (await facade.GetBatchesAsync()).FirstOrDefault(x => x.Id == id);
    return batch is null
        ? Results.NotFound(new ErrorResponse("Партия не найдена."))
        : Results.Ok(BatchResponse.From(batch));
})
    .WithTags("Партии")
    .WithSummary("Получить партию по идентификатору")
    .Produces<BatchResponse>()
    .Produces<ErrorResponse>(StatusCodes.Status404NotFound);

app.MapPost("/api/batches", async (CreateBatchRequest request, InventoryFacade facade) =>
{
    try
    {
        var batch = await facade.ReceiveBatchAsync(new Batch
        {
            ProductId = request.ProductId,
            BatchNumber = request.BatchNumber,
            Quantity = request.Quantity,
            ExpiryDate = request.ExpiryDate,
            PurchasePrice = request.PurchasePrice
        });
        return Results.Created($"/api/batches/{batch.Id}", BatchResponse.From(batch));
    }
    catch (ArgumentException ex) { return Results.BadRequest(new ErrorResponse(ex.Message)); }
})
    .WithTags("Партии")
    .WithSummary("Приём новой партии")
    .Produces<BatchResponse>(StatusCodes.Status201Created)
    .Produces<ErrorResponse>(StatusCodes.Status400BadRequest);

app.MapPost("/api/batches/{id:int}/writeoffs", async (int id, WriteOffRequest request, InventoryFacade facade) =>
{
    try
    {
        var result = await facade.WriteOffAsync(id, request.Quantity, request.UserId,
            request.Reason, comment: request.Comment ?? "");
        return Results.Ok(WriteOffResponse.From(result));
    }
    catch (KeyNotFoundException ex) { return Results.NotFound(new ErrorResponse(ex.Message)); }
    catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
    {
        return Results.BadRequest(new ErrorResponse(ex.Message));
    }
})
    .WithTags("Списания")
    .WithSummary("Оформить списание по партии")
    .Produces<WriteOffResponse>()
    .Produces<ErrorResponse>(StatusCodes.Status400BadRequest)
    .Produces<ErrorResponse>(StatusCodes.Status404NotFound);

app.MapGet("/api/writeoffs", async (BatchService service) =>
    Results.Ok((await service.GetWriteOffsAsync()).Select(WriteOffResponse.From).ToArray()))
    .WithTags("Списания")
    .WithSummary("История списаний")
    .Produces<WriteOffResponse[]>();

app.Run();

/// <summary>Параметры приёмки партии. Остаток, дата приёмки и статус устанавливаются сервисом.</summary>
public record CreateBatchRequest(int ProductId, string BatchNumber, int Quantity,
    DateTime ExpiryDate, decimal PurchasePrice);

/// <summary>Параметры списания товара.</summary>
public record WriteOffRequest(int Quantity, int UserId, string Reason, string? Comment = null);

/// <summary>Сообщение об ошибке складской операции.</summary>
public record ErrorResponse(string Error);

// DTO отделяют HTTP-ответы от EF Core: обратные навигационные свойства
// не сериализуются, циклических ссылок и хешей паролей в ответах нет.
/// <summary>Данные категории для HTTP-ответа.</summary>
public record CategoryResponse(int Id, string Name, string Description, bool RequiresSpecialConditions)
{
    public static CategoryResponse From(Category item) =>
        new(item.Id, item.Name, item.Description, item.RequiresSpecialConditions);
}

/// <summary>Данные товара для HTTP-ответа.</summary>
public record ProductResponse(int Id, string Name, int CategoryId, CategoryResponse? Category,
    string Unit, string Manufacturer, int MinShelfLifeDays, decimal Price, string Barcode, string Description)
{
    public static ProductResponse From(Product item) =>
        new(item.Id, item.Name, item.CategoryId,
            item.Category is null ? null : CategoryResponse.From(item.Category),
            item.Unit, item.Manufacturer, item.MinShelfLifeDays, item.Price, item.Barcode, item.Description);
}

/// <summary>Данные партии для HTTP-ответа.</summary>
public record BatchResponse(int Id, int ProductId, ProductResponse? Product, string BatchNumber,
    int Quantity, int Remaining, DateTime ReceiptDate, DateTime ExpiryDate, decimal PurchasePrice, string Status)
{
    public static BatchResponse From(Batch item) =>
        new(item.Id, item.ProductId, item.Product is null ? null : ProductResponse.From(item.Product),
            item.BatchNumber, item.Quantity, item.Remaining, item.ReceiptDate,
            item.ExpiryDate, item.PurchasePrice, item.Status);
}

/// <summary>Данные списания для HTTP-ответа без конфиденциальных данных пользователя.</summary>
public record WriteOffResponse(int Id, int BatchId, BatchResponse? Batch, int UserId,
    int Quantity, DateTime Date, string Reason, string Comment)
{
    public static WriteOffResponse From(WriteOff item) =>
        new(item.Id, item.BatchId, item.Batch is null ? null : BatchResponse.From(item.Batch),
            item.UserId, item.Quantity, item.Date, item.Reason, item.Comment);
}
