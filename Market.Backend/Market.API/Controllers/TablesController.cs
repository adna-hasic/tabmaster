using Market.Application.Modules.Cafe.Tables.Commands.Create;
using Market.Application.Modules.Cafe.Tables.Commands.Delete;
using Market.Application.Modules.Cafe.Tables.Commands.Update;
using Market.Application.Modules.Cafe.Tables.Queries.List;
using Market.Application.Modules.Cafe.Tables.Queries.GetById;
using Market.Application.Modules.Cafe.Tables.Queries.GetTableQrCode;
using Market.Shared.Constants;
using Market.Shared.Options;
using Microsoft.Extensions.Options;
using QRCoder;

namespace Market.API.Controllers
{
    [ApiController]
    [Route("[controller]")]
    [Authorize(Policy = PolicyNames.Admin)]
    public class TablesController(ISender sender) : ControllerBase
    {
        [HttpGet("{id:int}")]
        public async Task<GetTableByIdQueryDto> GetById(int id, CancellationToken ct)
        {
            var table = await sender.Send(new GetTableByIdQuery { Id = id }, ct);

            return table;
        }

        [HttpGet("{id:int}/qr-code")]
        [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
        public async Task<FileContentResult> GetQrCode(
    int id,
    [FromServices] IOptions<FrontendOptions> frontendOptions,
    CancellationToken cancellationToken)
        {
            var table = await sender.Send(
                new GetTableQrCodeQuery(id), cancellationToken);

            var baseUrl = frontendOptions.Value.BaseUrl.Trim();
            if (!Uri.TryCreate(baseUrl, UriKind.Absolute, out var address)
                || (address.Scheme != Uri.UriSchemeHttp && address.Scheme != Uri.UriSchemeHttps)
                || address.Query.Length > 0
                || address.Fragment.Length > 0)
            {
                throw new InvalidOperationException(
                    "Frontend:BaseUrl must be an absolute HTTP or HTTPS base URL without a query or fragment.");
            }

            var url = $"{address.AbsoluteUri.TrimEnd('/')}/table/{table.TableToken}";

            using var qrData = QRCodeGenerator.GenerateQrCode(url, QRCodeGenerator.ECCLevel.M);
            using var qrCode = new PngByteQRCode(qrData);

            return File(qrCode.GetGraphic(8), "image/png", $"table-{table.TableNumber}.png");
        }

        [HttpPost]
        public async Task<ActionResult<int>> Create(CreateTableCommand command, CancellationToken ct)
        {
            int id = await sender.Send(command, ct);

            return CreatedAtAction(nameof(GetById), new { id }, new { id });
        }

        [HttpPut("{id:int}")]
        public async Task Update(int id, UpdateTableCommand command, CancellationToken ct)
        {
            command.Id = id;
            await sender.Send(command, ct);
        }

        [HttpDelete("{id:int}")]
        public async Task Delete(int id, CancellationToken ct)
        {
            await sender.Send(new DeleteTableCommand { Id = id }, ct);
        }

        [HttpGet]
        public async Task<PageResult<ListTablesQueryDto>> List([FromQuery] ListTablesQuery query, CancellationToken ct)
        {
            var result = await sender.Send(query, ct);
            return result;
        }
    }
}
