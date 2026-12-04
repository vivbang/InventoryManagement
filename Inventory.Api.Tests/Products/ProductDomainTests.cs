using Inventory.Api.Domain;

namespace Inventory.Api.Tests.Products;

public class ProductDomainTests
{
    [Fact]
    public void Constructor_WithValidValues_CreatesProduct()
    {
        var product = new Product(
            Guid.NewGuid(),
            "Test Product",
            100,
            20,
            5,
            1);

        Assert.Equal(20, product.TotalStock);
        Assert.Equal(5, product.ReservedStock);
        Assert.Equal(15, product.AvailableStock);
    }

    [Fact]
    public void Constructor_WithNegativePrice_ThrowsException()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new Product(
                Guid.NewGuid(),
                "Test Product",
                -10,
                20,
                0,
                1));
    }

    [Fact]
    public void Constructor_WithReservedStockGreaterThanTotal_ThrowsException()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new Product(
                Guid.NewGuid(),
                "Test Product",
                100,
                10,
                15,
                1));
    }
}