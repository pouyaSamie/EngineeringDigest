using EngineeringDigest.Application.Abstractions;
using EngineeringDigest.Application.Messaging;
using Microsoft.Extensions.Logging;

namespace EngineeringDigest.Infrastructure.Messaging;

public sealed class OperationalLogHandlers(
    IOperationalLogMaintenanceService maintenanceService,
    ILogger<OperationalLogHandlers> logger)
{
    public async Task Handle(CleanupOperationalLogs command, CancellationToken cancellationToken)
    {
        var removed = await maintenanceService.ClearByRetentionAsync(cancellationToken);
        if (removed > 0)
        {
            logger.LogInformation("Cleaned up {RemovedCount} operational logs by retention settings.", removed);
        }
    }
}
