using System;
using System.Collections.Generic;
using System.Text;

namespace Market.Application.Modules.Cafe.Tables.Queries.GetTableByToken
{
    public sealed class GetTableByTokenQueryHandler(IAppDbContext context)
    : IRequestHandler<GetTableByTokenQuery, GetTableByTokenQueryDto>
    {
        public async Task<GetTableByTokenQueryDto> Handle(
            GetTableByTokenQuery request,
            CancellationToken cancellationToken)
        {
            if (request.Token.Length != 64 || !request.Token.All(Uri.IsHexDigit))
            {
                throw new MarketNotFoundException("QR kod stola nije važeći.");
            }

            var token = request.Token.ToUpperInvariant();
            var table = await context.CafeTables
                .Where(x => x.TableToken == token && x.IsEnabled)
                .Select(x => new GetTableByTokenQueryDto(x.TableNumber))
                .SingleOrDefaultAsync(cancellationToken);

            return table
                ?? throw new MarketNotFoundException("QR kod stola nije važeći.");
        }
    }
}
