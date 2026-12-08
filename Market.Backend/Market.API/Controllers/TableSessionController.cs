using Market.Application.Modules.Cafe.Tables.Queries.GetTableByToken;
using Market.Application.Modules.Sales.Orders.Commands.Create;

namespace Market.API.Controllers
{
    [ApiController]
    [Route("api/table-session")]
    public sealed class TableSessionController(ISender sender) : ControllerBase
    {
        [AllowAnonymous]
        [HttpGet]
        [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
        public Task<GetTableByTokenQueryDto> GetByToken(
            [FromQuery] string? token,
            CancellationToken cancellationToken)
        {
            return sender.Send(
                new GetTableByTokenQuery(token ?? string.Empty),
                cancellationToken);
        }

        [AllowAnonymous]
        [HttpPost("orders")]
        public async Task<IActionResult> CreateOrder(
            [FromHeader(Name = "X-Table-Token")] string? token,
            CreateOrderCommand command,
            CancellationToken cancellationToken)
        {
            command.GuestTableToken = token ?? string.Empty;
            var id = await sender.Send(command, cancellationToken);
            return StatusCode(StatusCodes.Status201Created, new { id });
        }
    }
}
