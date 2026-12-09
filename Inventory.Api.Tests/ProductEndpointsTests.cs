using System.Net;
using System.Net.Http.Json;
using Inventory.Api.Tests.Infrastructure;

using Inventory.Api.Contracts.Products;

namespace Inventory.Api.Tests.Products;

public class ProductEndpointsTests
    : IClassFixture<InventoryApiFactory>, IAsyncLifetime
{
    private readonly HttpClient _client;
    private readonly InventoryApiFactory _factory;

    public ProductEndpointsTests(InventoryApiFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();

        _client.DefaultRequestHeaders.Add(
        "X-Test-Role", "inventory-admin");
    }

    public async Task InitializeAsync()
    {
        await _factory.InitializeDatabaseAsync();
    }

    public Task DisposeAsync()
    {
        _client.Dispose();
        return Task.CompletedTask;
    }

    [Fact]
    public async Task CreateProduct_WithValidRequest_ReturnsCreated()
    {
        var request = new
        {
            name = "Integration Test Product",
            price = 100,
            stockQuantity = 10
        };

        var response = await _client.PostAsJsonAsync(
            "/api/v1/products", request);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    [Fact]
    public async Task CreateProduct_WithInvalidRequest_ReturnBadRequest()
    {
        var request = new
        {
            name = "",
            price = -10,
            stockQuantity = -5
        };

        var response = await _client.PostAsJsonAsync("/api/v1/products", request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task GetProduct_WithUnknownId_ReturnsNotFound()
    {
        var response = await _client.GetAsync(
            $"/api/v1/products/{Guid.NewGuid()}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task GetProduct_AfterCreation_ReturnsCreatedProduct()
    {
        var request = new
        {
            name = "Retrieval Test Product",
            price = 150,
            stockQuantity = 20
        };

        var createResponse = await _client.PostAsJsonAsync(
            "/api/v1/products", request);

        createResponse.EnsureSuccessStatusCode();

        var createdProduct = await createResponse.Content
            .ReadFromJsonAsync<ProductResponse>();

        var getResponse = await _client.GetAsync(
            $"/api/v1/products/{createdProduct!.Id}");

        getResponse.EnsureSuccessStatusCode();

        var retrievedProduct = await getResponse.Content
            .ReadFromJsonAsync<ProductResponse>();

        Assert.NotNull(retrievedProduct);
        Assert.Equal(createdProduct.Id, retrievedProduct.Id);
        Assert.Equal(request.name, retrievedProduct.Name);
        Assert.Equal(20, retrievedProduct.AvailableStock);
    }

    [Fact]
    public async Task UpdateProduct_WithStaleVersion_ReturnsConflict()
    {
        var createRequest = new
        {
            name = "Concurrency Test",
            price = 100,
            stockQuantity = 10
        };

        var createResponse = await _client.PostAsJsonAsync(
            "/api/v1/products", createRequest);

        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);

        var product = await createResponse.Content
            .ReadFromJsonAsync<ProductResponse>();

        Assert.NotNull(product);

        var updateRequest = new
        {
            name = "Updated Product",
            price = 120,
            stockQuantity = 10,
            version = product.Version
        };

        // First update succeeds.
        var firstUpdate = await _client.PutAsJsonAsync(
            $"/api/v1/products/{product.Id}", updateRequest);

        Assert.Equal(HttpStatusCode.OK, firstUpdate.StatusCode);

        // Reuse the original version: this should be stale.
        var secondUpdate = await _client.PutAsJsonAsync(
            $"/api/v1/products/{product.Id}", updateRequest);

        Assert.Equal(HttpStatusCode.Conflict, secondUpdate.StatusCode);
    }
}