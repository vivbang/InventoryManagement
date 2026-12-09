using Inventory.Api.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.TestHost;

namespace Inventory.Api.Tests.Infrastructure;

public class InventoryApiFactory : WebApplicationFactory<Program>
{
    private readonly SqliteConnection _connection =
        new("Data Source=:memory:");

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        _connection.Open();        
        
        // Modify the app dependency-injection registration
        builder.ConfigureServices(services =>
        {
            // Removes the existing DbContextOptions<InventoryDbContext> registration, 
            // which may point to the normal development or production database.
            services.RemoveAll<DbContextOptions<InventoryDbContext>>();

            // When WebApplicationFactory starts your API, it executes the normal Program.cs registrations first.
            // Your test factory then adds SQLite. Without removing the original registrations, EF Core can encounter both SQL Server and SQLite provider configurations.
            // EF Core doesn't allow one DbContext service provider to use both database providers simultaneously.
            services.RemoveAll<IDbContextOptionsConfiguration<InventoryDbContext>>();

            // Registers the context to use the test’s SQLite connection instead.
            services.AddDbContext<InventoryDbContext>(options =>
                options.UseSqlite(_connection));

            services.AddAuthentication(options =>
            {
                options.DefaultAuthenticateScheme = TestAuthHandler.SchemeName;
                options.DefaultChallengeScheme = TestAuthHandler.SchemeName;
            }).AddScheme<AuthenticationSchemeOptions, TestAuthHandler>(
                TestAuthHandler.SchemeName,
                _ => { });
        });

        builder.UseEnvironment("Testing");
    }

    public async Task InitializeDatabaseAsync()
    {
        using var scope = Services.CreateScope();

        // Gets the configured database context from that scope.
        var db = scope.ServiceProvider
            .GetRequiredService<InventoryDbContext>();

        // Creates the database schema if it doesn’t already exist. 
        // This is convenient for tests, but it doesn’t apply EF Core migrations. 
        // If production uses migrations and you want tests to verify that migration path, use migrations in the test setup instead.
        await db.Database.EnsureCreatedAsync();
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);

        if (disposing)
            _connection.Dispose();
    }
}