using System.Text.Json;
using EngineeringDigest.Domain.Entities;
using EngineeringDigest.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Serilog.Core;
using Serilog.Events;

namespace EngineeringDigest.Infrastructure.Operations;

public sealed class DatabaseOperationalLogSink(IDbContextFactory<EngineeringDigestDbContext> dbContextFactory) : ILogEventSink
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private static readonly string[] SkippedSources =
    [
        "Microsoft.EntityFrameworkCore",
        "Npgsql",
        typeof(DatabaseOperationalLogSink).FullName!
    ];

    public void Emit(LogEvent logEvent)
    {
        var source = GetString(logEvent.Properties, "SourceContext");
        if (source is not null && SkippedSources.Any(source.StartsWith))
        {
            return;
        }

        try
        {
            using var dbContext = dbContextFactory.CreateDbContext();
            dbContext.OperationalLogs.Add(new OperationalLog
            {
                Timestamp = logEvent.Timestamp,
                Level = logEvent.Level.ToString(),
                Source = source,
                Message = logEvent.RenderMessage(),
                CorrelationId = GetString(logEvent.Properties, "CorrelationId"),
                TraceId = GetString(logEvent.Properties, "TraceId"),
                Actor = FirstString(logEvent.Properties, "Actor", "User", "UserName"),
                VideoId = FirstGuid(logEvent.Properties, "VideoId"),
                ArticleId = FirstGuid(logEvent.Properties, "ArticleId"),
                JobId = FirstGuid(logEvent.Properties, "JobId"),
                Exception = logEvent.Exception?.ToString(),
                DetailsJson = JsonSerializer.Serialize(ToDetails(logEvent.Properties), JsonOptions)
            });
            dbContext.SaveChanges();
        }
        catch
        {
            // Logging must never break request or worker execution.
        }
    }

    private static Dictionary<string, string?> ToDetails(IReadOnlyDictionary<string, LogEventPropertyValue> properties) =>
        properties.ToDictionary(x => x.Key, x => RenderPropertyValue(x.Value));

    private static string? FirstString(IReadOnlyDictionary<string, LogEventPropertyValue> properties, params string[] names) =>
        names.Select(name => GetString(properties, name)).FirstOrDefault(value => !string.IsNullOrWhiteSpace(value));

    private static Guid? FirstGuid(IReadOnlyDictionary<string, LogEventPropertyValue> properties, params string[] names) =>
        names.Select(name => GetString(properties, name))
            .Where(value => !string.IsNullOrWhiteSpace(value))
            .Select(value => Guid.TryParse(value, out var parsed) ? parsed : (Guid?)null)
            .FirstOrDefault(value => value.HasValue);

    private static string? GetString(IReadOnlyDictionary<string, LogEventPropertyValue> properties, string name) =>
        properties.TryGetValue(name, out var value) ? RenderPropertyValue(value) : null;

    private static string? RenderPropertyValue(LogEventPropertyValue value) =>
        value switch
        {
            ScalarValue { Value: null } => null,
            ScalarValue { Value: string text } => text,
            ScalarValue { Value: Guid guid } => guid.ToString(),
            ScalarValue { Value: DateTimeOffset dateTime } => dateTime.ToString("O"),
            ScalarValue { Value: DateTime dateTime } => dateTime.ToString("O"),
            ScalarValue { Value: bool boolean } => boolean.ToString(),
            ScalarValue { Value: IFormattable formattable } => formattable.ToString(null, System.Globalization.CultureInfo.InvariantCulture),
            ScalarValue { Value: var scalar } => scalar?.ToString(),
            _ => value.ToString()
        };
}
