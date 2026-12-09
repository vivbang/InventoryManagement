
using System.Net;
using System.Net.Http.Headers;
using Inventory.Api.Tests.Infrastructure;
using Xunit;
using System.Net.Http.Json;

namespace Inventory.Api.Tests.Authorization;

public class AuthorizationTests : IClassFixture<InventoryApiFactory>, IAsyncLifetime
{
    private readonly HttpClient _client;
    private readonly InventoryApiFactory _factory;

    public AuthorizationTests(InventoryApiFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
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
    public async Task GetProducts_WithoutAuthentication_ReturnsUnauthorized()
    {
        var response = await _client.GetAsync("/api/v1/products");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task GetProducts_AsInventoryUser_ReturnsOk()
    {
        var request = new HttpRequestMessage(HttpMethod.Get, "/api/v1/products");
        request.Headers.Add("X-Test-Role", "inventory-user");

        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task CreateProduct_AsInventoryUser_ReturnsForbidden()
    {
        var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/products");
        request.Headers.Add("X-Test-Role", "inventory-user");
        request.Content = JsonContent.Create(new
        {
            name = "Test Product",
            price = 100,
            stockQuantity = 10
        });

        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task CreateProduct_AsInventoryAdmin_ReturnsCreated()
    {
        var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/products");
        request.Headers.Add("X-Test-Role", "inventory-admin");
        request.Content = JsonContent.Create(new
        {
            name = "Admin Test Product",
            price = 100,
            stockQuantity = 10
        });

        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }
}
