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
            var table = await TableTokenLookup.FindActiveAsync(
                context,
                request.Token,
                cancellationToken);

            return new GetTableByTokenQueryDto(table.TableNumber);
        }
    }
}
