using System;
using System.Collections.Generic;
using System.Text;

namespace Market.Application.Modules.Cafe.Tables.Queries.GetTableQrCode
{
    public sealed record GetTableQrCodeQuery(int Id)
    : IRequest<TableQrCodeData>;

    public sealed record TableQrCodeData(int TableNumber, string TableToken);
}
