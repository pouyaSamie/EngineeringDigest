namespace EngineeringDigest.Application.Abstractions;

public interface IApplicationSettingsService
{
    Task<T> GetAsync<T>(string key, T defaultValue, CancellationToken cancellationToken = default);
    Task SetAsync<T>(string key, T value, string? description = null, CancellationToken cancellationToken = default);
}
