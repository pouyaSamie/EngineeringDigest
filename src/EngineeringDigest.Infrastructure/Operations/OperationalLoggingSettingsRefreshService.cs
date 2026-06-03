using EngineeringDigest.Infrastructure.Settings;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace EngineeringDigest.Infrastructure.Operations;

public sealed class OperationalLoggingSettingsRefreshService(
    IServiceScopeFactory scopeFactory,
    ILogger<OperationalLoggingSettingsRefreshService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(60));
        await RefreshAsync(stoppingToken);

        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            await RefreshAsync(stoppingToken);
        }
    }

    private async Task RefreshAsync(CancellationToken cancellationToken)
    {
        try
        {
            using var scope = scopeFactory.CreateScope();
            var provider = scope.ServiceProvider.GetRequiredService<OperationalLoggingSettingsProvider>();
            var settings = await provider.GetAsync(cancellationToken);
            OperationalLoggingLevelSwitch.Switch.MinimumLevel = settings.MinimumLogEventLevel;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogWarning(ex, "Failed to refresh operational logging settings.");
        }
    }
}
