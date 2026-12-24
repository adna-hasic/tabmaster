using Market.Domain.Entities.Cafe;
using System;
using System.Collections.Generic;
using System.Text;

namespace Market.Application.Modules.Cafe.Tables
{
    internal static class TableTokenLookup
    {
        public static async Task<CafeTableEntity> FindActiveAsync(
            IAppDbContext context,
            string token,
            CancellationToken cancellationToken)
        {
            if (token.Length != 64 || !token.All(Uri.IsHexDigit))
            {
                throw new MarketNotFoundException("QR kod stola nije važeći.", "table.token.invalid");
            }

            var normalizedToken = token.ToUpperInvariant();

            var table = await context.CafeTables
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    x => x.TableToken == normalizedToken && x.IsEnabled,
                    cancellationToken);

            return table
                ?? throw new MarketNotFoundException("QR kod stola nije važeći.", "table.token.invalid");
        }
    }
}
