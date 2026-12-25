using Market.Domain.Entities.Sales;

namespace Market.Application.Modules.Sales.Orders.Queries.TableOrders;

public sealed class ListTableOrdersQuery : BasePagedQuery<TableOrderDto>
{
    public OrderStatusType? Status { get; init; }
}

public sealed class ListTableOrdersQueryHandler(IAppDbContext ctx, IAppCurrentUser currentUser)
    : IRequestHandler<ListTableOrdersQuery, PageResult<TableOrderDto>>
{
    public async Task<PageResult<TableOrderDto>> Handle(ListTableOrdersQuery request, CancellationToken ct)
    {
        if (!currentUser.IsAdmin && !currentUser.IsEmployee)
            throw new MarketForbiddenException("Nemate pristup narudžbama stolova.");

        var query = TableOrderProjection.Project(ctx)
            .Where(order => order.Status == OrderStatusType.Draft ||
                            order.Status == OrderStatusType.Confirmed ||
                            order.Status == OrderStatusType.Paid);

        if (request.Status is not null)
            query = query.Where(order => order.Status == request.Status);

        return await PageResult<TableOrderDto>.FromQueryableAsync(
            query.OrderByDescending(order => order.OrderedAtUtc).ThenByDescending(order => order.Id),
            request.Paging, ct);
    }
}
