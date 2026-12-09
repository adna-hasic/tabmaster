using Market.Application.Modules.Catalog.CatalogHome.Queries.GetCatalogHome;
using Market.Application.Modules.Catalog.Menu.Queries.GetMenu;
using Market.Shared.Dtos;
using System.Net;
using System.Net.Http.Json;

namespace Market.Tests.CatalogTests.IntegrationTests;

[Collection(IntegrationTestCollection.Name)]
public class CatalogIntegrationTests
{
    private readonly CustomWebApplicationFactory<Program> _factory;

    public CatalogIntegrationTests(CustomWebApplicationFactory<Program> factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Get_CatalogHome_Anonymous_ReturnsSeededData()
    {
        // Arrange
        var client = _factory.CreateClient(); // no Bearer token

        // Act
        var home = await client.GetFromJsonAsync<GetCatalogHomeQueryDto>("/Catalog/home?categoryLimit=3&productLimit=5");

        // Assert
        Assert.NotNull(home);
        Assert.Equal(3, home.Categories.Count);
        Assert.Equal(5, home.NewestProducts.Count);
        Assert.NotEmpty(home.Promotions);
        Assert.Equal(home.Promotions.OrderBy(p => p.SortOrder).Select(p => p.Id), home.Promotions.Select(p => p.Id));
        Assert.True(home.Stats.TotalProducts >= home.NewestProducts.Count);
    }

    [Fact]
    public async Task Get_Menu_Anonymous_ReturnsProductsWithMatchingCategories()
    {
        using var client = _factory.CreateClient();

        using var response = await client.GetAsync("/Catalog/menu");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var menu = await response.Content.ReadFromJsonAsync<GetMenuQueryDto>();

        Assert.NotNull(menu);
        Assert.NotEmpty(menu.Categories);
        Assert.NotEmpty(menu.Products);

        var categoryIds = menu.Categories.Select(category => category.Id).ToHashSet();
        Assert.All(menu.Products, product => Assert.Contains(product.CategoryId, categoryIds));
    }

    [Fact]
    public async Task Get_Menu_Anonymous_ExcludesInactiveProductsAndCategories()
    {
        using var admin = await _factory.GetAuthenticatedClientAsync();
        using var guest = _factory.CreateClient();

        var initialMenu = await guest.GetFromJsonAsync<GetMenuQueryDto>("/Catalog/menu");
        Assert.NotNull(initialMenu);
        Assert.NotEmpty(initialMenu.Categories);
        var activeCategoryId = initialMenu.Categories.First().Id;
        var suffix = Guid.NewGuid().ToString("N");
        var categoryName = $"Inactive category {suffix}";
        var productName = $"Inactive product {suffix}";

        using var categoryResponse = await admin.PostAsJsonAsync("/ProductCategories", new
        {
            Name = categoryName,
            IsEnabled = false
        });
        categoryResponse.EnsureSuccessStatusCode();

        using var productResponse = await admin.PostAsJsonAsync("/Products", new
        {
            Name = productName,
            Price = 3.50m,
            StockQuantity = 5,
            CategoryId = activeCategoryId,
            IsEnabled = false
        });
        productResponse.EnsureSuccessStatusCode();

        var menu = await guest.GetFromJsonAsync<GetMenuQueryDto>("/Catalog/menu");

        Assert.NotNull(menu);
        Assert.DoesNotContain(menu.Categories, category => category.Name == categoryName);
        Assert.DoesNotContain(menu.Products, product => product.Name == productName);
    }

    [Fact]
    public async Task Post_Promotion_EndBeforeStart_ShouldReturnFieldErrorOnEndsAtUtc()
    {
        // Arrange
        var client = await _factory.GetAuthenticatedClientAsync(); // admin
        var request = new
        {
            Title = "Pogrešan period",
            ImageUrl = "https://example.com/banner.jpg",
            IsActive = true,
            StartsAtUtc = new DateTime(2026, 11, 10, 0, 0, 0, DateTimeKind.Utc),
            EndsAtUtc = new DateTime(2026, 11, 1, 0, 0, 0, DateTimeKind.Utc),
            SortOrder = 1
        };

        // Act
        var response = await client.PostAsJsonAsync("/Promotions", request);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var error = await response.Content.ReadFromJsonAsync<ErrorDto>();
        var fieldError = Assert.Single(error!.Errors!);
        Assert.Equal("endsAtUtc", fieldError.Field);
    }

    [Fact]
    public async Task Get_Promotions_NonAdmin_ShouldReturnForbidden()
    {
        // Arrange
        var client = await _factory.GetAuthenticatedClientAsync(
            CustomWebApplicationFactory<Program>.EmployeeEmail,
            CustomWebApplicationFactory<Program>.EmployeePassword);

        // Act
        var response = await client.GetAsync("/Promotions");

        // Assert
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }
}
