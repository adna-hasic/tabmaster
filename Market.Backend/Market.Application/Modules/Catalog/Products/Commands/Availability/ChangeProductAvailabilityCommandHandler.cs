namespace Market.Application.Modules.Catalog.Products.Commands.Availability;

public sealed class ChangeProductAvailabilityCommandHandler(IAppDbContext db, IAppCurrentUser currentUser)
    : IRequestHandler<ChangeProductAvailabilityCommand>
{
    public async Task Handle(ChangeProductAvailabilityCommand request, CancellationToken ct)
    {
        if (!currentUser.IsAdmin && !currentUser.IsEmployee)
            throw new MarketForbiddenException("Nemate dozvolu za promjenu dostupnosti proizvoda.");

        var product = await db.Products.FirstOrDefaultAsync(p => p.Id == request.Id, ct)
            ?? throw new MarketNotFoundException("Proizvod nije pronađen.");

        db.Products.Entry(product).Property(p => p.IsAvailable).CurrentValue = request.IsAvailable;
        db.Products.Entry(product).Property(p => p.IsAvailable).IsModified = true;
        await db.SaveChangesAsync(ct);
    }
}
