using System;
using System.Collections.Generic;
using System.Text;

namespace Market.Application.Modules.Catalog.Menu.Queries.GetMenu
{
    public sealed class GetMenuProductDto
    {
        public required int Id { get; init; }
        public required string Name { get; init; }
        public required string? Description { get; init; }
        public required bool IsAvailable { get; init; }
        public required int StockQuantity { get; init; }
        public required decimal Price { get; init; }
        public required int CategoryId { get; init; }
        public required string? ImageUrl { get; init; }
    }
}
