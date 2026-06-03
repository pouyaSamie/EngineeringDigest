namespace EngineeringDigest.Application.Abstractions;

public interface IOperationalLogMaintenanceService
{
    Task<int> ClearAllAsync(CancellationToken cancellationToken = default);
    Task<int> ClearOlderThanAsync(DateTimeOffset cutoff, CancellationToken cancellationToken = default);
    Task<int> ClearByRetentionAsync(CancellationToken cancellationToken = default);
}
