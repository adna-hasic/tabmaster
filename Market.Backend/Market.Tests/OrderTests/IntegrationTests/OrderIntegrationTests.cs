using Market.Application.Common;
using Market.Application.Modules.Catalog.ProductCategories.Queries.List;
using Market.Application.Modules.Cafe.Tables.Queries.GetTableByToken;
using Market.Application.Modules.Sales.Orders.Queries.GetById;
using Market.Domain.Entities.Cafe;
using Market.Domain.Entities.Sales;
using Market.Shared.Dtos;
using Microsoft.Extensions.DependencyInjection;
using System.Net;
using System.Net.Http.Json;

namespace Market.Tests.OrderTests.IntegrationTests;

[Collection(IntegrationTestCollection.Name)]
public class OrderIntegrationTests
{
    private readonly CustomWebApplicationFactory<Program> _factory;

    public OrderIntegrationTests(CustomWebApplicationFactory<Program> factory)
    {
        _factory = factory;
    }

    /// <summary>
    /// Creates a product as admin (in the first enabled seeded category) and returns its id.
    /// </summary>
    private static async Task<int> CreateProductAsync(HttpClient adminClient, decimal price, bool isEnabled = true)
    {
        var categories = await adminClient.GetFromJsonAsync<PageResult<ListProductCategoriesQueryDto>>("/ProductCategories?onlyEnabled=true");

        var response = await adminClient.PostAsJsonAsync("/Products", new
        {
            Name = $"Order test {Guid.NewGuid():N}",
            Price = price,
            StockQuantity = 10,
            CategoryId = categories!.Items[0].Id,
            IsEnabled = isEnabled
        });
        response.EnsureSuccessStatusCode();

        var result = await response.Content.ReadFromJsonAsync<Dictionary<string, int>>();
        return result!["id"];
    }

    /// <summary>
    /// Creates a draft order with one item (2 × <paramref name="productId"/>) and returns the order and its item id.
    /// </summary>
    private static async Task<(int OrderId, int ItemId)> CreateOrderAsync(HttpClient client, int productId, string? note = null)
    {
        var response = await client.PostAsJsonAsync("/Orders", new
        {
            Items = new[] { new { ProductId = productId, Quantity = 2m, Note = note } }
        });
        response.EnsureSuccessStatusCode();

        var orderId = (await response.Content.ReadFromJsonAsync<Dictionary<string, int>>())!["id"];
        var order = await client.GetFromJsonAsync<GetOrderByIdQueryDto>($"/Orders/{orderId}");
        return (orderId, Assert.Single(order!.Items).Id);
    }

    [Fact]
    public async Task Put_Order_ExistingItemGetsAnotherProduct_UsesPriceOfTheNewProduct()
    {
        // Arrange
        var admin = await _factory.GetAuthenticatedClientAsync();
        var firstProductId = await CreateProductAsync(admin, price: 10m);
        var secondProductId = await CreateProductAsync(admin, price: 25m);
        var (orderId, itemId) = await CreateOrderAsync(admin, firstProductId, "No sugar");

        // Act: the same item (Id), another product
        var response = await admin.PutAsJsonAsync($"/Orders/{orderId}", new
        {
            Items = new[] { new { Id = itemId, ProductId = secondProductId, Quantity = 2m } }
        });
        var order = await admin.GetFromJsonAsync<GetOrderByIdQueryDto>($"/Orders/{orderId}");

        // Assert: 2 × 25 = 50
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var item = Assert.Single(order!.Items);
        Assert.Equal(itemId, item.Id);
        Assert.Equal(secondProductId, item.Product.ProductId);
        Assert.Null(item.Note);
        Assert.Equal(25m, item.UnitPrice);
        Assert.Equal(50m, item.Subtotal);
        Assert.Equal(50m, item.Total);
        Assert.Equal(50m, order.TotalAmount);

        // Ticket 126: address and city of the user who placed the order (seeded admin)
        Assert.Equal("Maršala Tita 1", order.User.UserAddress);
        Assert.Equal("Sarajevo", order.User.UserCity);
    }

    [Fact]
    public async Task Put_Order_ExistingItemGetsDisabledProduct_ShouldReturnConflict()
    {
        // Arrange
        var admin = await _factory.GetAuthenticatedClientAsync();
        var enabledProductId = await CreateProductAsync(admin, price: 10m);
        var disabledProductId = await CreateProductAsync(admin, price: 10m, isEnabled: false);
        var (orderId, itemId) = await CreateOrderAsync(admin, enabledProductId);

        // Act
        var response = await admin.PutAsJsonAsync($"/Orders/{orderId}", new
        {
            Items = new[] { new { Id = itemId, ProductId = disabledProductId, Quantity = 1m } }
        });

        // Assert
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task CreateOrder_ProductBecomesUnavailable_RejectsEntireOrder(bool isGuest)
    {
        using var admin = await _factory.GetAuthenticatedClientAsync();
        using var guest = _factory.CreateClient();
        var availableId = await CreateProductAsync(admin, price: 10m);
        var unavailableId = await CreateProductAsync(admin, price: 15m);
        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<DatabaseContext>();
        var orderCount = await db.Orders.CountAsync();
        var itemCount = await db.OrderItems.CountAsync();
        using var request = new HttpRequestMessage(HttpMethod.Post, isGuest ? "/api/table-session/orders" : "/Orders")
        {
            Content = JsonContent.Create(new
            {
                PaymentMethod = PaymentMethodType.Cash,
                Items = new[]
                {
                    new { ProductId = availableId, Quantity = 1m, ExpectedUnitPrice = 10m },
                    new { ProductId = unavailableId, Quantity = 1m, ExpectedUnitPrice = 15m }
                }
            })
        };

        if (isGuest)
        {
            var table = await CreateCafeTableAsync(92003);
            request.Headers.Add("X-Table-Token", table.TableToken);
        }

        using var availability = await admin.PutAsJsonAsync($"/Products/{unavailableId}/availability",
            new { IsAvailable = false });
        availability.EnsureSuccessStatusCode();

        using var response = await (isGuest ? guest : admin).SendAsync(request);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        var error = await response.Content.ReadFromJsonAsync<ErrorDto>();
        Assert.Equal("order.product.unavailable", error!.Code);
        Assert.Equal(unavailableId, error.ProductId);
        Assert.Equal(orderCount, await db.Orders.CountAsync());
        Assert.Equal(itemCount, await db.OrderItems.CountAsync());
    }

    [Fact]
    public async Task Put_Order_ProductBecomesUnavailable_KeepsDraftUnchanged()
    {
        using var admin = await _factory.GetAuthenticatedClientAsync();
        var productId = await CreateProductAsync(admin, price: 10m);
        var (orderId, itemId) = await CreateOrderAsync(admin, productId);
        using var availability = await admin.PutAsJsonAsync($"/Products/{productId}/availability",
            new { IsAvailable = false });
        availability.EnsureSuccessStatusCode();

        using var response = await admin.PutAsJsonAsync($"/Orders/{orderId}", new
        {
            Items = new[] { new { Id = itemId, ProductId = productId, Quantity = 3m } }
        });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        var error = await response.Content.ReadFromJsonAsync<ErrorDto>();
        Assert.Equal("order.product.unavailable", error!.Code);
        var order = await admin.GetFromJsonAsync<GetOrderByIdQueryDto>($"/Orders/{orderId}");
        Assert.Equal(2m, Assert.Single(order!.Items).Quantity);
    }

    [Fact]
    public async Task CreateOrder_ItemNotes_AreStoredOnTheirOwnLines()
    {
        using var admin = await _factory.GetAuthenticatedClientAsync();
        var firstId = await CreateProductAsync(admin, price: 10m);
        var secondId = await CreateProductAsync(admin, price: 20m);
        var thirdId = await CreateProductAsync(admin, price: 30m);
        var longestNote = new string('a', OrderItemEntity.NoteMaxLength);

        using var response = await admin.PostAsJsonAsync("/Orders", new
        {
            Note = "Order note",
            Items = new[]
            {
                new { ProductId = firstId, Quantity = 2, Note = "  No sugar\nExtra ice  " },
                new { ProductId = secondId, Quantity = 1, Note = longestNote },
                new { ProductId = thirdId, Quantity = 1, Note = "  \t" }
            }
        });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var orderId = (await response.Content.ReadFromJsonAsync<Dictionary<string, int>>())!["id"];
        var order = (await admin.GetFromJsonAsync<GetOrderByIdQueryDto>($"/Orders/{orderId}"))!;
        Assert.Equal("Order note", order.Note);
        Assert.Equal(70m, order.TotalAmount);
        var byProduct = order.Items.ToDictionary(item => item.Product.ProductId);
        Assert.Equal("No sugar\nExtra ice", byProduct[firstId].Note);
        Assert.Equal(longestNote, byProduct[secondId].Note);
        Assert.Null(byProduct[thirdId].Note);

        using var update = await admin.PutAsJsonAsync($"/Orders/{orderId}", new
        {
            Note = order.Note,
            Items = new[] { new { byProduct[firstId].Id, ProductId = firstId, Quantity = 3 } }
        });
        Assert.Equal(HttpStatusCode.NoContent, update.StatusCode);
        var updated = (await admin.GetFromJsonAsync<GetOrderByIdQueryDto>($"/Orders/{orderId}"))!;
        Assert.Equal("No sugar\nExtra ice", Assert.Single(updated.Items).Note);
    }

    [Fact]
    public async Task CreateOrder_ItemNoteExceedsLimit_RejectsEntireOrder()
    {
        using var admin = await _factory.GetAuthenticatedClientAsync();
        var productId = await CreateProductAsync(admin, price: 10m);

        using var response = await admin.PostAsJsonAsync("/Orders", new
        {
            Items = new[]
            {
                new { ProductId = productId, Quantity = 1, Note = new string('a', OrderItemEntity.NoteMaxLength + 1) }
            }
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<DatabaseContext>();
        Assert.False(await db.OrderItems.AnyAsync(x => x.ProductId == productId));
    }

    [Fact]
    public async Task GuestOrder_ValidToken_SavesOrderForTableWithoutUser()
    {
        var table = await CreateCafeTableAsync(92001);
        using var admin = await _factory.GetAuthenticatedClientAsync();
        var productId = await CreateProductAsync(admin, price: 10m);
        using var guest = _factory.CreateClient();

        var session = await guest.GetFromJsonAsync<GetTableByTokenQueryDto>(
            $"/api/table-session?token={table.TableToken}");
        Assert.Equal(table.TableNumber, session!.TableNumber);

        using var request = CreateGuestOrderRequest(table.TableToken, productId, "  Oat milk  ");
        using var response = await guest.SendAsync(request);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var orderId = (await response.Content.ReadFromJsonAsync<Dictionary<string, int>>())!["id"];
        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<DatabaseContext>();
        var order = await db.Orders.Include(x => x.Items).SingleAsync(x => x.Id == orderId);
        Assert.Equal(table.Id, order.CafeTableId);
        Assert.Equal(PaymentMethodType.Cash, order.PaymentMethod);
        Assert.Null(order.MarketUserId);
        var item = Assert.Single(order.Items);
        Assert.Equal(productId, item.ProductId);
        Assert.Equal(10m, item.UnitPrice);
        Assert.Equal(1m, item.Quantity);
        Assert.Equal(10m, item.Total);
        Assert.Null(item.DiscountPercent);
        Assert.Null(item.DiscountAmount);
        Assert.Equal(10m, order.TotalAmount);
        Assert.Equal("Oat milk", item.Note);

        var orderDetails = await admin.GetFromJsonAsync<GetOrderByIdQueryDto>($"/Orders/{orderId}");
        Assert.Equal("Gost", orderDetails!.User.UserFirstname);
        Assert.Equal("Oat milk", Assert.Single(orderDetails.Items).Note);

        using var guestDetails = await guest.GetAsync($"/Orders/{orderId}");
        Assert.Equal(HttpStatusCode.Unauthorized, guestDetails.StatusCode);
    }

    [Fact]
    public async Task GuestOrder_TableDisabledAfterOpeningMenu_RejectsOrder()
    {
        var table = await CreateCafeTableAsync(92002);
        using var guest = _factory.CreateClient();
        using var session = await guest.GetAsync($"/api/table-session?token={table.TableToken}");
        Assert.Equal(HttpStatusCode.OK, session.StatusCode);

        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<DatabaseContext>();
        var storedTable = await db.CafeTables.SingleAsync(x => x.Id == table.Id);
        storedTable.IsEnabled = false;
        await db.SaveChangesAsync();

        using var request = CreateGuestOrderRequest(table.TableToken, productId: 1);
        using var response = await guest.SendAsync(request);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("table.token.invalid", (await response.Content.ReadFromJsonAsync<ErrorDto>())!.Code);
        Assert.False(await db.Orders.AnyAsync(x => x.CafeTableId == table.Id));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("invalid-token")]
    [InlineData("0123456789ABCDEF0123456789ABCDEF0123456789ABCDEF0123456789ABCDEF")]
    public async Task GuestOrder_MissingInvalidOrUnknownToken_ReturnsNotFound(string? token)
    {
        using var guest = _factory.CreateClient();
        using var request = CreateGuestOrderRequest(token, productId: 1);
        using var response = await guest.SendAsync(request);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("table.token.invalid", (await response.Content.ReadFromJsonAsync<ErrorDto>())!.Code);
    }

    [Fact]
    public async Task GuestOrder_SameTable_CreatesSeparateOrders()
    {
        var table = await CreateCafeTableAsync(92004);
        using var admin = await _factory.GetAuthenticatedClientAsync();
        var productId = await CreateProductAsync(admin, 10m);
        using var guest = _factory.CreateClient();
        foreach (var note in new[] { "Bez šećera", "Sa mlijekom" })
        {
            using var request = CreateGuestOrderRequest(table.TableToken, productId, note);
            using var response = await guest.SendAsync(request);
            Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        }
        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<DatabaseContext>();
        var orders = await db.Orders.Include(x => x.Items).Where(x => x.CafeTableId == table.Id).ToListAsync();
        Assert.Equal(2, orders.Count);
        Assert.Equal(2, orders.Select(x => x.ReferenceNumber).Distinct().Count());
        Assert.All(orders, order =>
        {
            Assert.Null(order.MarketUserId);
            Assert.Equal(10m, order.TotalAmount);
        });
        Assert.Contains(orders, x => x.Items.Single().Note == "Bez šećera");
        Assert.Contains(orders, x => x.Items.Single().Note == "Sa mlijekom");
    }

    [Theory]
    [InlineData("zero")]
    [InlineData("negative")]
    [InlineData("fraction")]
    [InlineData("aboveLimit")]
    [InlineData("empty")]
    [InlineData("nullItem")]
    [InlineData("duplicate")]
    [InlineData("orderNote")]
    [InlineData("itemNote")]
    [InlineData("missingPrice")]
    [InlineData("negativePrice")]
    public async Task GuestOrder_InvalidPayload_ReturnsBadRequest(string scenario)
    {
        var table = await CreateCafeTableAsync(92010 + Array.IndexOf(new[] { "zero", "negative", "fraction", "aboveLimit", "empty", "nullItem", "duplicate", "orderNote", "itemNote", "missingPrice", "negativePrice" }, scenario));
        using var guest = _factory.CreateClient();
        var item = new { ProductId = 1, Quantity = scenario switch
        {
            "zero" => 0m, "negative" => -1m, "fraction" => 1.5m, "aboveLimit" => 1000m, _ => 1m
        }, ExpectedUnitPrice = scenario == "missingPrice" ? (decimal?)null : scenario == "negativePrice" ? -1m : 10m,
            Note = scenario == "itemNote" ? new string('a', 501) : null };
        object?[] items = scenario switch
        {
            "empty" => [],
            "nullItem" => [null],
            "duplicate" => [item, item],
            _ => [item]
        };
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/table-session/orders")
        {
            Content = JsonContent.Create(new { PaymentMethod = PaymentMethodType.Cash, Items = items, Note = scenario == "orderNote" ? new string('a', 501) : null })
        };
        request.Headers.Add("X-Table-Token", table.TableToken);
        using var response = await guest.SendAsync(request);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("validation.error", (await response.Content.ReadFromJsonAsync<ErrorDto>())!.Code);
        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<DatabaseContext>();
        Assert.False(await db.Orders.AnyAsync(x => x.CafeTableId == table.Id));
    }

    [Fact]
    public async Task GuestOrder_ChangedPrice_RejectsThenAcceptsRefreshedPrice()
    {
        var table = await CreateCafeTableAsync(92030);
        using var admin = await _factory.GetAuthenticatedClientAsync();
        var firstId = await CreateProductAsync(admin, 10m);
        var secondId = await CreateProductAsync(admin, 10m);
        using var guest = _factory.CreateClient();
        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<DatabaseContext>();
        var product = await db.Products.SingleAsync(x => x.Id == secondId);
        product.Price = 12.50m;
        await db.SaveChangesAsync();
        var itemCount = await db.OrderItems.CountAsync();

        foreach (var expectedPrice in new[] { 10m, 12.50m })
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, "/api/table-session/orders")
            {
                Content = JsonContent.Create(new
                {
                    PaymentMethod = PaymentMethodType.Card,
                    Note = "Poslužiti zajedno",
                    Items = new[]
                    {
                        new { ProductId = firstId, Quantity = 1m, ExpectedUnitPrice = 10m, Note = "Bez šećera" },
                        new { ProductId = secondId, Quantity = 2m, ExpectedUnitPrice = expectedPrice, Note = "Sa mlijekom" }
                    }
                })
            };
            request.Headers.Add("X-Table-Token", table.TableToken);
            using var response = await guest.SendAsync(request);
            if (expectedPrice == 10m)
            {
                Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
                Assert.Equal("order.product.priceChanged", (await response.Content.ReadFromJsonAsync<ErrorDto>())!.Code);
                Assert.False(await db.Orders.AnyAsync(x => x.CafeTableId == table.Id));
                Assert.Equal(itemCount, await db.OrderItems.CountAsync());
            }
            else
            {
                Assert.Equal(HttpStatusCode.Created, response.StatusCode);
                var order = await db.Orders.Include(x => x.Items).SingleAsync(x => x.CafeTableId == table.Id);
                Assert.Equal(35m, order.TotalAmount);
                Assert.Equal(PaymentMethodType.Card, order.PaymentMethod);
                Assert.Equal("Poslužiti zajedno", order.Note);
                var item = order.Items.Single(x => x.ProductId == secondId);
                Assert.Equal(12.50m, item.UnitPrice);
                Assert.Equal(2m, item.Quantity);
                Assert.Equal("Sa mlijekom", item.Note);
            }
        }
    }

    [Fact]
    public async Task GuestOrder_NonexistentProduct_DoesNotInvalidateTable()
    {
        var table = await CreateCafeTableAsync(92031);
        using var guest = _factory.CreateClient();
        using var request = CreateGuestOrderRequest(table.TableToken, int.MaxValue);
        using var response = await guest.SendAsync(request);
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("entity.error", (await response.Content.ReadFromJsonAsync<ErrorDto>())!.Code);
        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<DatabaseContext>();
        Assert.False(await db.Orders.AnyAsync(x => x.CafeTableId == table.Id));
    }

    private async Task<CafeTableEntity> CreateCafeTableAsync(int tableNumber)
    {
        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<DatabaseContext>();
        var table = new CafeTableEntity { TableNumber = tableNumber };
        db.CafeTables.Add(table);
        await db.SaveChangesAsync();
        return table;
    }

    private static HttpRequestMessage CreateGuestOrderRequest(string? token, int productId, string? note = null)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, "/api/table-session/orders")
        {
            Content = JsonContent.Create(new { PaymentMethod = PaymentMethodType.Cash, Items = new[] { new { ProductId = productId, Quantity = 1m, Note = note, ExpectedUnitPrice = 10m } } })
        };

        if (token is not null)
        {
            request.Headers.Add("X-Table-Token", token);
        }

        return request;
    }
}
