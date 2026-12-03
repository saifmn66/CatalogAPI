
using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using ProductCatalog.Api.Data;
using ProductCatalog.Api.Models;
using Xunit;

namespace ProductCatalog.Tests;

public class ProductIntegrationTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;

    public ProductIntegrationTests(WebApplicationFactory<Program> factory)
    {
        var envConnectionString =
            Environment.GetEnvironmentVariable("ConnectionStrings__CatalogDbConnection");

        _factory = factory.WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Testing");

            builder.ConfigureServices((context, services) =>
            {
                var connectionString = envConnectionString;
                if (string.IsNullOrWhiteSpace(connectionString))
                {
                    var baseConnectionString =
                        context.Configuration.GetConnectionString("CatalogDbConnection");

                    if (string.IsNullOrWhiteSpace(baseConnectionString))
                    {
                        throw new InvalidOperationException(
                            "ConnectionStrings:CatalogDbConnection is not configured. Set ConnectionStrings__CatalogDbConnection or configure appsettings.");
                    }

                    var csb = new SqlConnectionStringBuilder(baseConnectionString)
                    {
                        InitialCatalog = "CatalogTestDb"
                    };
                    connectionString = csb.ConnectionString;
                }

                services.RemoveAll<DbContextOptions<AppDbContext>>();
                services.RemoveAll<DbContextOptions>();

                services.AddDbContext<AppDbContext>(options =>
                {
                    options.UseSqlServer(connectionString);
                });
            });
        });
    }

    [Fact]
    public async Task AddProduct_And_VerifyPersistenceInRealDatabase()
    {
        var client = _factory.CreateClient();

        using (var setupScope = _factory.Services.CreateScope())
        {
            var setupDb = setupScope.ServiceProvider.GetRequiredService<AppDbContext>();
            await setupDb.Database.EnsureCreatedAsync();
        }

        var uniqueName = "Serveur-Rack-" + Guid.NewGuid().ToString("N")[..6];

        var product = new Product
        {
            Name = uniqueName,
            Price = 1299.99m
        };

        // 1. Insert product through API
        var postResponse = await client.PostAsJsonAsync(
            "/api/create-product",
            product
        );

        Assert.Equal(HttpStatusCode.Created, postResponse.StatusCode);

        // 2. Verify persistence directly in SQL Server
        using var scope = _factory.Services.CreateScope();

        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var persistedProduct = await db.Products
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Name == uniqueName);

        Assert.NotNull(persistedProduct);
        Assert.Equal(uniqueName, persistedProduct.Name);
        Assert.Equal(1299.99m, persistedProduct.Price);
    }
}
