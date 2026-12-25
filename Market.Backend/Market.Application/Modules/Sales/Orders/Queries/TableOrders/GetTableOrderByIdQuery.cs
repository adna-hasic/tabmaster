namespace Market.Application.Modules.Sales.Orders.Queries.TableOrders;

public sealed record GetTableOrderByIdQuery(int Id) : IRequest<TableOrderDto>;

public sealed class GetTableOrderByIdQueryHandler(IAppDbContext ctx, IAppCurrentUser currentUser)
    : IRequestHandler<GetTableOrderByIdQuery, TableOrderDto>
{
    public async Task<TableOrderDto> Handle(GetTableOrderByIdQuery request, CancellationToken ct)
    {
        if (!currentUser.IsAdmin && !currentUser.IsEmployee)
            throw new MarketForbiddenException("Nemate pristup narudžbama stolova.");

        return await TableOrderProjection.Project(ctx).SingleOrDefaultAsync(order => order.Id == request.Id, ct)
            ?? throw new MarketNotFoundException("Narudžba stola nije pronađena.");
    }
}
