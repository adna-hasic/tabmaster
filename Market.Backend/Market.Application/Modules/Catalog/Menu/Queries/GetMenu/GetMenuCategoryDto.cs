using System;
using System.Collections.Generic;
using System.Text;

namespace Market.Application.Modules.Catalog.Menu.Queries.GetMenu
{
    public sealed class GetMenuCategoryDto
    {
        public required int Id { get; init; }
        public required string Name { get; init; }
    }
}
