using Market.Domain.Entities.Sales;

namespace Market.Application.Modules.Sales.Orders.Queries.TableOrders;

public sealed class TableOrderDto
{
    public int Id { get; init; }
    public required string ReferenceNumber { get; init; }
    public int TableNumber { get; init; }
    public DateTime OrderedAtUtc { get; init; }
    public DateTime? PaidAtUtc { get; init; }
    public OrderStatusType Status { get; init; }
    public PaymentMethodType? PaymentMethod { get; init; }
    public decimal TotalAmount { get; init; }
    public string? Note { get; init; }
    public required List<TableOrderItemDto> Items { get; init; }
}

public sealed class TableOrderItemDto
{
    public int Id { get; init; }
    public int ProductId { get; init; }
    public required string ProductName { get; init; }
    public decimal Quantity { get; init; }
    public string? Note { get; init; }
    public decimal UnitPrice { get; init; }
    public decimal Total { get; init; }
}

internal static class TableOrderProjection
{
    public static IQueryable<TableOrderDto> Project(IAppDbContext ctx) =>
        from order in ctx.Orders.AsNoTracking()
        join table in ctx.CafeTables.IgnoreQueryFilters().AsNoTracking()
            on order.CafeTableId equals (int?)table.Id
        select new TableOrderDto
        {
            Id = order.Id,
            ReferenceNumber = order.ReferenceNumber,
            TableNumber = table.TableNumber,
            OrderedAtUtc = order.OrderedAtUtc,
            PaidAtUtc = order.PaidAtUtc,
            Status = order.Status,
            PaymentMethod = order.PaymentMethod,
            TotalAmount = order.TotalAmount,
            Note = order.Note,
            Items = order.Items.Select(item => new TableOrderItemDto
            {
                Id = item.Id,
                ProductId = item.ProductId,
                ProductName = item.Product!.Name,
                Quantity = item.Quantity,
                Note = item.Note,
                UnitPrice = item.UnitPrice,
                Total = item.Total
            }).ToList()
        };
}
