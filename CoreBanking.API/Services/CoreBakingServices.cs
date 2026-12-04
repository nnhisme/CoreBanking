using CoreBanking.Infrastructure.Data;

namespace CoreBanking.API.Services;

public class CoreBankingServices(CoreBankingDbContext dbContext, ILogger<CoreBankingServices> logger)
{
    public ILogger<CoreBankingServices> Logger => logger;

    public CoreBankingDbContext DbContext { get; } = dbContext;
}