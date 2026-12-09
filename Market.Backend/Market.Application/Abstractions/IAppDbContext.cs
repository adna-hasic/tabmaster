using Market.Domain.Entities.Finance;
using Microsoft.EntityFrameworkCore.Storage;
using Market.Domain.Entities.Sales;
using Market.Domain.Entities.Cafe;

namespace Market.Application.Abstractions;

// Application layer
public interface IAppDbContext
{
    DbSet<CafeTableEntity> CafeTables { get; }
    DbSet<ProductEntity> Products { get; }
    DbSet<ProductCategoryEntity> ProductCategories { get; }
    DbSet<PromotionEntity> Promotions { get; }
    DbSet<MarketUserEntity> Users { get; }
    DbSet<RefreshTokenEntity> RefreshTokens { get; }
    DbSet<PasswordResetTokenEntity> PasswordResetTokens { get; }

    DbSet<OrderEntity> Orders{ get; }
    DbSet<OrderItemEntity> OrderItems { get; }

    DbSet<CurrencyEntity> Currencies { get; }
    DbSet<ExchangeRateEntity> ExchangeRates { get; }

    Task<IDbContextTransaction?> BeginOrderWriteTransactionAsync(CancellationToken ct);
    Task<int> SaveChangesAsync(CancellationToken ct);
}
