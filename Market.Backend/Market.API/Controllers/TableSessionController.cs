using Market.Application.Modules.Cafe.Tables.Queries.GetTableByToken;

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
    }
}
