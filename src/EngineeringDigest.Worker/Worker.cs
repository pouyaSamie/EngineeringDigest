using EngineeringDigest.Application.Messaging;
using EngineeringDigest.Infrastructure.Settings;
using Wolverine;

namespace EngineeringDigest.Worker;

public sealed class Worker(
    IMessageBus bus,
    IHostApplicationLifetime lifetime,
    IServiceScopeFactory scopeFactory,
    ILogger<Worker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await WaitForHostStartedAsync(stoppingToken);
        logger.LogInformation("Engineering Digest worker started.");
        var lastCleanup = DateTimeOffset.MinValue;
        var lastOperationalLogCleanup = DateTimeOffset.MinValue;
        var lastMetadataRefresh = DateTimeOffset.MinValue;
        var lastEngineeringIntelligence = DateTimeOffset.MinValue;
        while (!stoppingToken.IsCancellationRequested)
        {
            await bus.PublishAsync(new DiscoverVideos());

            var now = DateTimeOffset.UtcNow;
            if (now - lastCleanup > TimeSpan.FromHours(1))
            {
                await bus.PublishAsync(new CleanupAbandonedJobs());
                await bus.PublishAsync(new CleanupFailedTransientRecords());
                lastCleanup = now;
            }

            var logCleanupInterval = await GetOperationalLogCleanupIntervalAsync(stoppingToken);
            if (now - lastOperationalLogCleanup > logCleanupInterval)
            {
                await bus.PublishAsync(new CleanupOperationalLogs());
                lastOperationalLogCleanup = now;
            }

            if (now - lastMetadataRefresh > TimeSpan.FromHours(12))
            {
                await bus.PublishAsync(new RefreshChannelMetadata());
                lastMetadataRefresh = now;
            }

            if (now - lastEngineeringIntelligence > TimeSpan.FromDays(1))
            {
                await bus.PublishAsync(new DetectTechnologyTrends());
                await bus.PublishAsync(new DetectKnowledgeGaps());
                await bus.PublishAsync(new DetectTechnicalDebtSignals());
                await bus.PublishAsync(new GenerateWeeklyEngineeringIntelligenceReport(WeekStart(now.UtcDateTime)));
                lastEngineeringIntelligence = now;
            }

            await Task.Delay(TimeSpan.FromMinutes(15), stoppingToken);
        }
    }

    private async Task<TimeSpan> GetOperationalLogCleanupIntervalAsync(CancellationToken cancellationToken)
    {
        try
        {
            using var scope = scopeFactory.CreateScope();
            var settings = await scope.ServiceProvider.GetRequiredService<OperationalLoggingSettingsProvider>().GetAsync(cancellationToken);
            return settings.CleanupInterval;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogWarning(ex, "Failed to read operational log cleanup settings. Falling back to daily cleanup.");
            return OperationalLoggingSettings.Defaults.CleanupInterval;
        }
    }

    private static DateOnly WeekStart(DateTime utcNow)
    {
        var date = DateOnly.FromDateTime(utcNow);
        var offset = ((int)date.DayOfWeek + 6) % 7;
        return date.AddDays(-offset);
    }

    private async Task WaitForHostStartedAsync(CancellationToken stoppingToken)
    {
        if (lifetime.ApplicationStarted.IsCancellationRequested)
        {
            return;
        }

        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        await using var stoppingRegistration = stoppingToken.UnsafeRegister(state => ((TaskCompletionSource)state!).TrySetCanceled(stoppingToken), started);
        await using var startedRegistration = lifetime.ApplicationStarted.UnsafeRegister(state => ((TaskCompletionSource)state!).TrySetResult(), started);
        await started.Task;
    }
}
