using Market.Domain.Entities.Sales;

namespace Market.Application.Modules.Sales.Orders.Commands.Create;

public class CreateOrderCommand : IRequest<int>
{
    [JsonIgnore]
    public string? GuestTableToken { get; set; }
    public string? Note { get; set; }
    public PaymentMethodType? PaymentMethod { get; set; }

    public List<CreateOrderCommandItem> Items { get; set; } = [];
}

public class CreateOrderCommandItem
{
    public int ProductId { get; set; }
    public decimal Quantity { get; set; }
    public decimal? ExpectedUnitPrice { get; set; }
    public string? Note { get; set; }
}