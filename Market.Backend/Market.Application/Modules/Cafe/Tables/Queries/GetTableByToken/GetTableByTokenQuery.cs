using System;
using System.Collections.Generic;
using System.Text;

namespace Market.Application.Modules.Cafe.Tables.Queries.GetTableByToken
{
    public sealed record GetTableByTokenQuery(string Token)
    : IRequest<GetTableByTokenQueryDto>;

    public sealed record GetTableByTokenQueryDto(int TableNumber);
}
