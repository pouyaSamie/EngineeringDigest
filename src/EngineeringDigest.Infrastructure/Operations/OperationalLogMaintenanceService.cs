using EngineeringDigest.Application.Abstractions;
using EngineeringDigest.Infrastructure.Persistence;
using EngineeringDigest.Infrastructure.Settings;
using Microsoft.EntityFrameworkCore;

namespace EngineeringDigest.Infrastructure.Operations;

public sealed class OperationalLogMaintenanceService(
    EngineeringDigestDbContext dbContext,
    OperationalLoggingSettingsProvider loggingSettings) : IOperationalLogMaintenanceService
{
    public async Task<int> ClearAllAsync(CancellationToken cancellationToken = default)
    {
        var logs = await dbContext.OperationalLogs.IgnoreQueryFilters().ToListAsync(cancellationToken);
        dbContext.OperationalLogs.RemoveRange(logs);
        await dbContext.SaveChangesAsync(cancellationToken);
        return logs.Count;
    }

    public async Task<int> ClearOlderThanAsync(DateTimeOffset cutoff, CancellationToken cancellationToken = default)
    {
        var logs = await dbContext.OperationalLogs.IgnoreQueryFilters()
            .Where(x => x.Timestamp < cutoff)
            .ToListAsync(cancellationToken);
        dbContext.OperationalLogs.RemoveRange(logs);
        await dbContext.SaveChangesAsync(cancellationToken);
        return logs.Count;
    }

    public async Task<int> ClearByRetentionAsync(CancellationToken cancellationToken = default)
    {
        var settings = await loggingSettings.GetAsync(cancellationToken);
        if (!settings.CleanupEnabled)
        {
            return 0;
        }

        return await ClearOlderThanAsync(settings.RetentionCutoff(DateTimeOffset.UtcNow), cancellationToken);
    }
}
