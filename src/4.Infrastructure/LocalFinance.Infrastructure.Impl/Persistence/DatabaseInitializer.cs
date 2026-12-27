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
        await InitialDataSeeder.SeedAsync(dbContext, cancellationToken);

        logger.LogInformation("Local Finance database ready.");
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
