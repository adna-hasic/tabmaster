using System;
using System.Collections.Generic;
using System.Text;

namespace Market.Application.Modules.Catalog.Menu.Queries.GetMenu
{
    public sealed class GetMenuQueryDto
    {
        public required List<GetMenuCategoryDto> Categories { get; init; }
        public required List<GetMenuProductDto> Products { get; init; }
    }
}
