
using Inventory.Api.Application.Products;
using Inventory.Api.Contracts.Products;
using Inventory.Api.Domain;
using Inventory.Api.Infrastructure.Persistence;

using Microsoft.EntityFrameworkCore;
using FluentValidation;
using System.ComponentModel.DataAnnotations;

var builder = WebApplication.CreateBuilder(args);

// Register OpenAPI services.
builder.Services.AddOpenApi();

builder.Services.AddDbContext<InventoryDbContext>(options => 
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("InventoryDatabase")
    ));

//We registered InventoryDbContext using AddDbContext, which defaults to Scoped.
// Our ProductService will depend on that context, so it should also be Scoped.

//Each request gets its own service and database context. This avoids sharing a non-thread-safe DbContext across requests.
builder.Services.AddScoped<ProductService>();

//It provides the standardized error response format:
builder.Services.AddProblemDetails();

//CreateProductRequestValidator acts as an assembly marker. 
// FluentValidation scans the entire assembly containing that class, not just that validator.
builder.Services.AddValidatorsFromAssemblyContaining<CreateProductRequestValidator>();
var app = builder.Build();

// Handles unhandled exceptions globally
app.UseExceptionHandler();

// Provides response bodies for otherwise empty error status codes, such as 404
app.UseStatusCodePages();

// Enable OpenAPI in development.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

static async Task<IResult?> ValidateAsync<T>(
    T request,
    IValidator<T> validator,
    CancellationToken cancellationToken
)
{
    var result = await validator.ValidateAsync(request, cancellationToken);
    if(result.IsValid)
    {
        return null;
    }

    var errors = result.Errors
                 .GroupBy(e=>e.PropertyName)
                 .ToDictionary(g=>g.Key,
                               g => g.Select(e=>e.ErrorMessage).ToArray());
    return Results.ValidationProblem(errors);
}

app.MapGet("api/v1/products", async(ProductService service, CancellationToken cancellationToken) =>
{
    var products =  await service.GetProductsAsync(cancellationToken);
    var response = products.Select(x=> new ProductResponse(x.Id, x.Name, x.Price, x.TotalStock, x.ReservedStock, x.AvailableStock, x.Version));
    return Results.Ok(response);
});

//{id:guid} constraint the parameter to a valid Guid
app.MapGet("api/v1/products/{id:guid}", async(Guid id, ProductService service, CancellationToken cancellationToken) =>
{
    var product = await service.GetProductAsync(id, cancellationToken);
    if(product is null)
    {
        return Results.NotFound();
    }
    var response = new ProductResponse(product.Id, product.Name, product.Price, 
                                       product.TotalStock, product.ReservedStock, product.AvailableStock, product.Version);
    return Results.Ok(response);
});

app.MapPost("api/v1/products", async(
    CreateProductRequest request,
    IValidator<CreateProductRequest> validator,
    ProductService service,
    CancellationToken cancellationToken) =>
{
    var validationResult = await ValidateAsync(request, validator, cancellationToken);
    
    if (validationResult is not null)
    return validationResult;

    var product = await service.CreateProductAsync(request.Name,
        request.Price,
        request.StockQuantity,
        cancellationToken);

      var response = new ProductResponse(
        product.Id,
        product.Name,
        product.Price,
        product.TotalStock,
        product.ReservedStock,
        product.AvailableStock,
        product.Version);

    return Results.Created($"/api/v1/products/{product.Id}", response);
});

app.MapPut("/api/v1/products/{id:guid}", async(
    Guid id, 
    UpdateProductRequest request,
    IValidator<UpdateProductRequest> validator,
    ProductService service,
    CancellationToken cancellationToken) =>
{
    var validationResults = await ValidateAsync(request, validator, cancellationToken);

    if(validationResults is not null)
    {
        return validationResults;
    }
    var result = await service.UpdateProductAsync(id, request.Name, request.Price ,request.StockQuantity, request.Version, cancellationToken);    
   
    return result.Status switch
    {
        ProductUpdateStatus.NotFound => Results.NotFound(),
        ProductUpdateStatus.Conflict =>
            Results.Conflict(new
            {
                Message = "Product was modified by another request. Retrieve the latest version and retry."
            }),
        ProductUpdateStatus.Updated =>
            Results.Ok(new ProductResponse(
                result.Product!.Id,
                result.Product.Name,
                result.Product.Price,
                result.Product.TotalStock,
                result.Product.ReservedStock,
                result.Product.AvailableStock,
                result.Product.Version)),

        _ => Results.StatusCode(500)        
    };    
});

app.MapGet("/health", () =>
{
    return Results.Ok(new
    {
        Status = "UP",
        Service = "Inventory.Api"
    });
});

app.MapDelete("/api/v1/products/{id:guid}",
    async(Guid id, long version, ProductService service, CancellationToken cancellationToken) =>
{
    var result = await service.DeleteProductAsync(id, version, cancellationToken);

    return result switch
    {
        ProductUpdateStatus.NotFound =>
            Results.NotFound(),

        ProductUpdateStatus.Conflict =>
            Results.Conflict(new
            {
                Message = "Product was modified. Retrieve the latest version before deleting."
            }),

        ProductUpdateStatus.Updated =>
            Results.NoContent(),

        _ => Results.StatusCode(500)
    };
});

app.MapPost("/api/v1/products/{id:guid}/reservations", async(
    Guid id, 
    ReserveStockRequest request, 
    ProductService service, 
    CancellationToken cancellationToken) =>
{
    if(request.Quantity <= 0)
    {
        return Results.BadRequest("Quantity must be greater than zero.");
    }

    var result = await service.ReserveStockAsync(id, request.Quantity, cancellationToken);

    return result.Status switch
    {
        ProductUpdateStatus.NotFound =>
            Results.NotFound(),

        ProductUpdateStatus.Conflict =>
            Results.Conflict("Insufficient available stock."),

        ProductUpdateStatus.Updated =>
            Results.Ok(result.Product),

        _ => Results.StatusCode(500)
    };

});

app.Run();

// This allows WebApplicationFactory<Program> in the test project to locate and start the application.
public partial class Program { }
