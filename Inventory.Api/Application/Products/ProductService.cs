
using System.Collections.Concurrent;
using System.Reflection.Metadata.Ecma335;
using Inventory.Api.Contracts.Products;
using Inventory.Api.Domain;
using Inventory.Api.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Inventory.Api.Application.Products;

public sealed class ProductService
{
    private readonly InventoryDbContext _dbContext;

    private readonly ILogger<ProductService> _logger;

    public ProductService(InventoryDbContext dbContext, ILogger<ProductService> logger)
    {
        _dbContext = dbContext;
        _logger = logger;
    }

    public async Task<Product> CreateProductAsync(
        string name,
        decimal price,
        int stockQuantity,
        CancellationToken cancellationToken = default)
    {
        var product = new Product(
            Guid.NewGuid(),
            name,
            price,
            stockQuantity);

        _dbContext.Products.Add(product);
        await _dbContext.SaveChangesAsync(cancellationToken);
        // The {ProductId} and {TotalStock} placeholders are structured properties, not simple string interpolation.
        // A logging system can filter and search for entries by ProductId or TotalStock independently.
        _logger.LogInformation(
            "Product {ProductId} created with initial stock {TotalStock}.",
            product.Id,
            product.TotalStock);

        return product;
    }

    public async Task<Product?> GetProductAsync(Guid id, CancellationToken cancellationToken = default)
    {
       //his is a read-only operation. EF Core normally tracks retrieved entities so it can detect changes later. 
       // We don't need that overhead here.
        return await _dbContext.Products
        .AsNoTracking()
        .FirstOrDefaultAsync(
            p => p.Id == id, cancellationToken
        );
    }

    public async Task<IReadOnlyCollection<Product>> GetProductsAsync(CancellationToken cancellationToken = default)
    {
        return await _dbContext.Products
        .AsNoTracking()
        .ToListAsync(cancellationToken);
    }

    public async Task<ProductUpdateResult> UpdateProductAsync(
    Guid id,
    string name,
    decimal price,
    int stockQuantity,    
    long expectedVesrison,
    CancellationToken cancellationToken = default)
    {
        var existingProduct = await _dbContext.Products.FirstOrDefaultAsync(p=>p.Id == id, cancellationToken);
        if(existingProduct is null)
        {
            return new(ProductUpdateStatus.NotFound, null);
        }

        if (existingProduct.Version != expectedVesrison)
        {
            return new(ProductUpdateStatus.Conflict, existingProduct);
        }

        // Total stock cannot be lower than already reserved stock.
        if (stockQuantity < existingProduct.ReservedStock)
            return new(ProductUpdateStatus.Conflict, existingProduct);

        var updatedProduct = new Product(id, name, price, stockQuantity, existingProduct.ReservedStock, existingProduct.Version + 1);
       //Version is configured as an EF Core concurrency token. EF includes its original value in the SQL UPDATE condition. 
       // If another request updates the row first, the update affects zero rows and EF throws DbUpdateConcurrencyException.
       _dbContext.Entry(existingProduct).CurrentValues.SetValues(updatedProduct);

        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
            return new(ProductUpdateStatus.Updated, updatedProduct);
        }
        catch (DbUpdateConcurrencyException)
        {
            return new(ProductUpdateStatus.Conflict, null);
        }
    }

    public async Task<ProductUpdateStatus> DeleteProductAsync(
    Guid id,
    long expectedVersion,
    CancellationToken cancellationToken = default)
    {
        var existingProduct = await _dbContext.Products.FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
        if (existingProduct is null)
            return ProductUpdateStatus.NotFound;

        if (existingProduct.Version != expectedVersion)
            return ProductUpdateStatus.Conflict;
            
        //The concurrency token protects deletion too: EF includes the original Version in the SQL DELETE condition. 
        // If another request updates the product first, the delete affects zero rows and EF reports a concurrency exception.
        _dbContext.Products.Remove(existingProduct);
        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
            return ProductUpdateStatus.Updated;
        }
        catch(DbUpdateConcurrencyException)
        {
            return ProductUpdateStatus.Conflict;
        }
        //We want to remove it only if the dictionary still contains the exact product version we inspected.
        // This prevents the following race:
        // 1. Client A reads version 1.
        // 2. Client B updates the product to version 2.
        // 3. Client A attempts deletion.
        // 4. The deletion fails because the current entry no longer matches version 1.    
        // if (!_products.TryRemove(
        //         new KeyValuePair<Guid, Product>(id, existingProduct)))
        // {
        //     return ProductUpdateStatus.Conflict;
        // }
    }


    public async Task<ProductUpdateResult> ReserveStockAsync(Guid id, int quantity, CancellationToken cancellationToken = default)
    {
        if (quantity <= 0)
            throw new ArgumentOutOfRangeException(nameof(quantity));

        var existingProduct = await _dbContext.Products
            .FirstOrDefaultAsync(p => p.Id == id, cancellationToken);

        if (existingProduct is null)
            return new(ProductUpdateStatus.NotFound, null);

        if (existingProduct.AvailableStock < quantity)
        {
            _logger.LogWarning(
                "Stock reservation rejected for product {ProductId}. Requested {Quantity}, available {AvailableStock}.",
                id,
                quantity,
                existingProduct.AvailableStock);
            return new(ProductUpdateStatus.Conflict, existingProduct);
        }

        var updatedProduct = new Product(
            existingProduct.Id,
            existingProduct.Name,
            existingProduct.Price,
            existingProduct.TotalStock,
            existingProduct.ReservedStock + quantity,
            existingProduct.Version + 1);

        _dbContext.Entry(existingProduct).CurrentValues.SetValues(updatedProduct);

        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
            return new(ProductUpdateStatus.Updated, updatedProduct);
        }
        catch (DbUpdateConcurrencyException)
        {
            return new(ProductUpdateStatus.Conflict, null);
        }
    }
}