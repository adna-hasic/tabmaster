namespace Market.Application.Common.Exceptions;

public sealed class OrderProductUnavailableException(int productId, string productName)
    : Exception($"Proizvod {productName} trenutno nije dostupan.")
{
    public const string ErrorCode = "order.product.unavailable";

    public int ProductId { get; } = productId;
}
