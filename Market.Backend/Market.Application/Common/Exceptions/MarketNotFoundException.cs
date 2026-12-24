namespace Market.Application.Common.Exceptions;

public sealed class MarketNotFoundException : Exception
{
    public string Code { get; }

    public MarketNotFoundException(string message, string code = "entity.error") : base(message)
    {
        Code = code;
    }
}
