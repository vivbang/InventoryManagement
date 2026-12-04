using Inventory.Api.Domain;

namespace Inventory.Api.Contracts.Products;

public enum ProductUpdateStatus
{
    Updated,
    NotFound,
    Conflict
}

public sealed record ProductUpdateResult(
    ProductUpdateStatus Status,
    Product? Product
);