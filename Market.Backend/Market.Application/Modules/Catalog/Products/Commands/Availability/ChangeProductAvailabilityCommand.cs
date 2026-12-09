namespace Market.Application.Modules.Catalog.Products.Commands.Availability;

public sealed class ChangeProductAvailabilityCommand : IRequest
{
    [JsonIgnore]
    public int Id { get; set; }

    public required bool IsAvailable { get; init; }
}
