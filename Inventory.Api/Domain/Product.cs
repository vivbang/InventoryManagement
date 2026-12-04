namespace Inventory.Api.Domain;

public sealed class Product
{
    public Guid Id { get; }
    public string Name { get; }
    public decimal Price { get; }

    public int TotalStock { get; }
    public int ReservedStock { get; }

    public int AvailableStock => TotalStock - ReservedStock;

    public long Version { get; }

    public Product(
        Guid id,
        string name,
        decimal price,
        int totalStock,
        int reservedStock = 0,
        long version = 1)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Product name is required.");

        if (price <= 0)
            throw new ArgumentOutOfRangeException(nameof(price));

        if (totalStock < 0)
            throw new ArgumentOutOfRangeException(nameof(totalStock));

        if (reservedStock < 0 || reservedStock > totalStock)
            throw new ArgumentOutOfRangeException(nameof(reservedStock));

        Id = id;
        Name = name.Trim();
        Price = price;
        TotalStock = totalStock;
        ReservedStock = reservedStock;
        Version = version;
    }
}