using Serilog.Events;

namespace EngineeringDigest.Infrastructure.Settings;

public sealed record OperationalLoggingSettings(
    string MinimumLevel,
    int RetentionDays,
    bool CleanupEnabled,
    int CleanupIntervalHours)
{
    public static OperationalLoggingSettings Defaults { get; } = new("Information", 7, true, 24);

    public TimeSpan CleanupInterval => TimeSpan.FromHours(Math.Clamp(CleanupIntervalHours, 1, 24 * 30));

    public DateTimeOffset RetentionCutoff(DateTimeOffset now) =>
        now.AddDays(-Math.Clamp(RetentionDays, 1, 3650));

    public LogEventLevel MinimumLogEventLevel =>
        Enum.TryParse<LogEventLevel>(MinimumLevel, ignoreCase: true, out var level)
            ? level
            : LogEventLevel.Information;
}
