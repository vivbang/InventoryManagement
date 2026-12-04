namespace Inventory.Api.Contracts.Products;

public sealed record CreateProductRequest(
    string Name,
    decimal Price,
    int StockQuantity
);