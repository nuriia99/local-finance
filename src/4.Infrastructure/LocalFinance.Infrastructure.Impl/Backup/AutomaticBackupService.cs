using LocalFinance.Application.Contracts.Backup;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace LocalFinance.Infrastructure.Impl.Backup;

public sealed class AutomaticBackupService(
    IServiceScopeFactory scopeFactory,
    ILogger<AutomaticBackupService> logger) : IHostedService
{
    private static readonly TimeSpan MinimumInterval = TimeSpan.FromHours(24);

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        try
        {
            await using var scope = scopeFactory.CreateAsyncScope();
            var backupService = scope.ServiceProvider.GetRequiredService<IBackupService>();
            var status = await backupService.GetStatusAsync(cancellationToken);
            if (!status.HasChanges)
            {
                return;
            }

            if (status.LastBackupAt is { } lastBackupAt
                && DateTimeOffset.UtcNow - lastBackupAt < MinimumInterval)
            {
                return;
            }

            var result = await backupService.CreateBackupAsync(cancellationToken);
            if (result.IsFailure)
            {
                logger.LogWarning("Automatic backup failed: {ErrorCode}", result.Error?.Code);
            }
        }
        catch (Exception exception)
        {
            logger.LogWarning("Automatic backup failed: {ErrorType}", exception.GetType().Name);
        }
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
