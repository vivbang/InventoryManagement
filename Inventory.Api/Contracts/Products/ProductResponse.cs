namespace Inventory.Api.Contracts.Products;

public sealed record ProductResponse(
    Guid Id,
    string Name,
    decimal Price,
    int TotalStock,
    int ReservedStock,
    int AvailableStock,
    long Version);