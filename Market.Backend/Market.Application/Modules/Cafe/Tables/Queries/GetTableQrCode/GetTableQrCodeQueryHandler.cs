using System;
using System.Collections.Generic;
using System.Text;

namespace Market.Application.Modules.Cafe.Tables.Queries.GetTableQrCode
{
    public sealed class GetTableQrCodeQueryHandler(IAppDbContext context)
        : IRequestHandler<GetTableQrCodeQuery, TableQrCodeData>
    {
        public async Task<TableQrCodeData> Handle(
            GetTableQrCodeQuery request,
            CancellationToken cancellationToken)
        {
            var table = await context.CafeTables
                .Where(x => x.Id == request.Id)
                .Select(x => new TableQrCodeData(x.TableNumber, x.TableToken))
                .SingleOrDefaultAsync(cancellationToken);

            if (table is null)
            {
                throw new MarketNotFoundException($"Sto (ID={request.Id}) nije pronađen!");
            }

            return table;
        }
    }
}
