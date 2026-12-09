using System;
using System.Collections.Generic;
using System.Text;

namespace Market.Application.Modules.Catalog.Menu.Queries.GetMenu
{
    public sealed class GetMenuQueryHandler(IAppDbContext context)
    : IRequestHandler<GetMenuQuery, GetMenuQueryDto>
    {
        public async Task<GetMenuQueryDto> Handle(
            GetMenuQuery request,
            CancellationToken cancellationToken)
        {
            var categories = await context.ProductCategories
                .AsNoTracking()
                .Where(category => category.IsEnabled)
                .OrderBy(category => category.Name)
                .ThenBy(category => category.Id)
                .Select(category => new GetMenuCategoryDto
                {
                    Id = category.Id,
                    Name = category.Name
                })
                .ToListAsync(cancellationToken);

            var products = await context.Products
                .AsNoTracking()
                .Where(product => product.IsEnabled && product.Category!.IsEnabled)
                .OrderBy(product => product.Name)
                .ThenBy(product => product.Id)
                .Select(product => new GetMenuProductDto
                {
                    Id = product.Id,
                    Name = product.Name,
                    Description = product.Description,
                    Price = product.Price,
                    IsAvailable = product.IsAvailable,
                    StockQuantity = product.StockQuantity,
                    CategoryId = product.CategoryId,
                    ImageUrl = product.ImageUrl
                })
                .ToListAsync(cancellationToken);

            return new GetMenuQueryDto
            {
                Categories = categories,
                Products = products
            };
        }
    }
}
