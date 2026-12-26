using LocalFinance.Domain.Categories;
using LocalFinance.Domain.Ledgers;
using LocalFinance.Domain.Profiles;
using LocalFinance.Infrastructure.Impl.Storage;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace LocalFinance.Infrastructure.Impl.Persistence;

public sealed class DatabaseInitializer(
    IServiceScopeFactory scopeFactory,
    IOptions<LocalStorageOptions> storageOptions,
    ILogger<DatabaseInitializer> logger) : IHostedService
{
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        var storage = storageOptions.Value;
        Directory.CreateDirectory(storage.DataDirectory);

        await using var scope = scopeFactory.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<LocalFinanceDbContext>();
        await dbContext.Database.MigrateAsync(cancellationToken);
        await SeedInitialProfilesAsync(dbContext, cancellationToken);

        logger.LogInformation("Local Finance database ready.");
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    private static async Task SeedInitialProfilesAsync(
        LocalFinanceDbContext dbContext,
        CancellationToken cancellationToken)
    {
        if (await dbContext.Profiles.AnyAsync(cancellationToken))
        {
            return;
        }

        var myProfile = Profile.CreateReal("Personal");
        var myLedger = Ledger.CreatePersonal(myProfile.Id);
        var demoProfile = Profile.CreateDemo();
        var demoLedger = Ledger.CreateDemo(demoProfile.Id);

        dbContext.Profiles.AddRange(myProfile, demoProfile);
        dbContext.Ledgers.AddRange(myLedger, demoLedger);
        dbContext.Categories.AddRange(
            Category.CreateDefaultInvestment(myLedger.Id),
            Category.CreateDefaultInvestment(demoLedger.Id));

        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
