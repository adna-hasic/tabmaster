using Market.Application.Common;
using Market.Application.Modules.Sales.Orders.Queries.TableOrders;
using Market.Domain.Entities.Cafe;
using Market.Domain.Entities.Sales;
using Market.Domain.Entities.Catalog;
using Microsoft.Extensions.DependencyInjection;
using System.Net;
using System.Net.Http.Json;

namespace Market.Tests.OrderTests.IntegrationTests;

[Collection(IntegrationTestCollection.Name)]
public class EmployeeOrderDashboardIntegrationTests(CustomWebApplicationFactory<Program> factory)
{
    [Fact]
    public async Task StaffDashboard_ShowsActiveTableOrdersAndDetails()
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<DatabaseContext>();
        var table = new CafeTableEntity { TableNumber = 93001 };
        var category = await db.ProductCategories.FirstAsync();
        var product = new ProductEntity
        {
            Name = "Dashboard coffee", Price = 4.50m, StockQuantity = 10,
            CategoryId = category.Id, IsEnabled = true, IsAvailable = true
        };
        db.CafeTables.Add(table);
        db.Products.Add(product);
        await db.SaveChangesAsync();

        using var guest = factory.CreateClient();
        foreach (var method in new[] { PaymentMethodType.Cash, PaymentMethodType.Card })
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, "/api/table-session/orders")
            {
                Content = JsonContent.Create(new
                {
                    PaymentMethod = method, Note = "Poslužiti zajedno",
                    Items = new[] { new { ProductId = product.Id, Quantity = 2, ExpectedUnitPrice = 4.50m, Note = "Bez šećera" } }
                })
            };
            request.Headers.Add("X-Table-Token", table.TableToken);
            using var response = await guest.SendAsync(request);
            Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        }
        var orders = await db.Orders.Where(x => x.CafeTableId == table.Id).OrderBy(x => x.Id).ToListAsync();
        Assert.Equal(2, orders.Count);
        using var employee = await factory.GetAuthenticatedClientAsync(
            CustomWebApplicationFactory<Program>.EmployeeEmail, CustomWebApplicationFactory<Program>.EmployeePassword);
        using var admin = await factory.GetAuthenticatedClientAsync();
        foreach (var client in new[] { employee, admin })
        {
            var page = await client.GetFromJsonAsync<PageResult<TableOrderDto>>("/Orders/table-orders?paging.pageSize=1000");
            var matches = page!.Items.Where(x => x.TableNumber == table.TableNumber).ToList();
            Assert.Equal(2, matches.Count);
            Assert.Equal(orders[1].Id, matches[0].Id);
            Assert.All(matches, order =>
            {
                Assert.Equal(9m, order.TotalAmount);
                Assert.Equal("Poslužiti zajedno", order.Note);
                Assert.Equal("Bez šećera", Assert.Single(order.Items).Note);
                Assert.Equal(2m, order.Items[0].Quantity);
            });
            var detail = await client.GetFromJsonAsync<TableOrderDto>($"/Orders/table-orders/{orders[0].Id}");
            Assert.Equal(PaymentMethodType.Cash, detail!.PaymentMethod);
            Assert.Equal(table.TableNumber, detail.TableNumber);
        }
        orders[0].Status = OrderStatusType.Completed;
        orders[1].Status = OrderStatusType.Confirmed;
        orders[1].PaymentMethod = null;
        table.IsEnabled = false;
        await db.SaveChangesAsync();
        var filtered = await employee.GetFromJsonAsync<PageResult<TableOrderDto>>("/Orders/table-orders?status=2&paging.pageSize=1000");
        var active = Assert.Single(filtered!.Items.Where(x => x.TableNumber == table.TableNumber));
        Assert.Equal(orders[1].Id, active.Id);
        Assert.Null(active.PaymentMethod);
        var completed = await employee.GetFromJsonAsync<TableOrderDto>($"/Orders/table-orders/{orders[0].Id}");
        Assert.Equal(OrderStatusType.Completed, completed!.Status);
        Assert.Equal(HttpStatusCode.NotFound, (await employee.GetAsync("/Orders/table-orders/2147483647")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await guest.GetAsync("/Orders/table-orders")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await guest.GetAsync($"/Orders/table-orders/{orders[0].Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await employee.GetAsync($"/Orders/{orders[0].Id}")).StatusCode);
    }

    [Theory]
    [InlineData("manager@market.local", "Manager123!")]
    [InlineData("nina.bijedic@email.com", "Customer123!")]
    public async Task Dashboard_NonAuthorizedRole_ReturnsForbidden(string email, string password)
    {
        using var client = await factory.GetAuthenticatedClientAsync(email, password);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync("/Orders/table-orders")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync("/Orders/table-orders/1")).StatusCode);
    }

    [Theory]
    [InlineData(null)]
    [InlineData(99)]
    public async Task GuestOrder_InvalidPaymentMethod_ReturnsBadRequest(int? method)
    {
        using var guest = factory.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/table-session/orders")
        {
            Content = JsonContent.Create(new { PaymentMethod = method, Items = new[] { new { ProductId = 1, Quantity = 1, ExpectedUnitPrice = 1m } } })
        };
        request.Headers.Add("X-Table-Token", new string('A', 64));
        using var response = await guest.SendAsync(request);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}
