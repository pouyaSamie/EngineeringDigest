using EngineeringDigest.Application.Abstractions;

namespace EngineeringDigest.Infrastructure.Settings;

public sealed class OperationalLoggingSettingsProvider(IApplicationSettingsService settings)
{
    public async Task<OperationalLoggingSettings> GetAsync(CancellationToken cancellationToken = default)
    {
        var defaults = OperationalLoggingSettings.Defaults;
        return new OperationalLoggingSettings(
            await settings.GetAsync(ApplicationSettingKeys.LoggingMinimumLevel, defaults.MinimumLevel, cancellationToken),
            await settings.GetAsync(ApplicationSettingKeys.LoggingRetentionDays, defaults.RetentionDays, cancellationToken),
            await settings.GetAsync(ApplicationSettingKeys.LoggingCleanupEnabled, defaults.CleanupEnabled, cancellationToken),
            await settings.GetAsync(ApplicationSettingKeys.LoggingCleanupIntervalHours, defaults.CleanupIntervalHours, cancellationToken));
    }
}
