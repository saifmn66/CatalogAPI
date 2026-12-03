
using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using ProductCatalog.Api.Data;
using ProductCatalog.Api.Models;
using Xunit;

namespace ProductCatalog.Tests;

public class ProductUnitTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;

    public ProductUnitTests(WebApplicationFactory<Program> factory)
    {
        var dbName = $"UnitTestingDb_{Guid.NewGuid()}";

        // Replace SQL Server with InMemoryDatabase for isolated tests.
        _factory = factory.WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Testing");

            builder.ConfigureServices(services =>
            {
                
                services.RemoveAll<DbContextOptions<AppDbContext>>();
                services.RemoveAll<DbContextOptions>();

                services.AddDbContext<AppDbContext>(options =>
                {
                    options.UseInMemoryDatabase(dbName);
                });
            });
        });
    }

    // 1. Unit test: Add a product (POST /api/create-product)
    [Fact]
    public async Task AddProduct_ReturnsCreated_WhenProductIsValid()
    {
        // Arrange
        var client = _factory.CreateClient();

        var newProduct = new Product
        {
            Name = "Clavier Mecanique",
            Price = 89.50m
        };

        // Act
        var response = await client.PostAsJsonAsync("/api/create-product", newProduct);

        // Assert
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var createdProduct = await response.Content.ReadFromJsonAsync<Product>();

        Assert.NotNull(createdProduct);
        Assert.Equal("Clavier Mecanique", createdProduct.Name);
        Assert.Equal(89.50m, createdProduct.Price);
    }

    // 2. Unit test: List products (GET /api/get-all-products)
    [Fact]
    public async Task GetAllProducts_ReturnsOkAndProductList()
    {
        // Arrange
        var client = _factory.CreateClient();

        var product = new Product
        {
            Name = "Ecran 27 pouces",
            Price = 250.00m
        };

        // Pre-insert a test product
        await client.PostAsJsonAsync("/api/create-product", product);

        // Act
        var response = await client.GetAsync("/api/get-all-products");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var products = await response.Content.ReadFromJsonAsync<List<Product>>();

        Assert.NotNull(products);
        Assert.NotEmpty(products);
        Assert.Contains(products, p => p.Name == "Ecran 27 pouces");
    }
}
