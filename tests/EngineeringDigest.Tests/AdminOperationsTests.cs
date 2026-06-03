using EngineeringDigest.Application.Abstractions;
using EngineeringDigest.Domain.Entities;
using EngineeringDigest.Infrastructure.Operations;
using EngineeringDigest.Infrastructure.Persistence;
using EngineeringDigest.Infrastructure.Settings;
using EngineeringDigest.Infrastructure.YouTube;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace EngineeringDigest.Tests;

public sealed class AdminOperationsTests
{
    [Fact]
    public void Operational_logging_settings_clamps_retention_and_interval()
    {
        var settings = new OperationalLoggingSettings("BadLevel", 0, true, 0);

        Assert.Equal(Serilog.Events.LogEventLevel.Information, settings.MinimumLogEventLevel);
        Assert.Equal(TimeSpan.FromHours(1), settings.CleanupInterval);
        Assert.Equal(DateTimeOffset.Parse("2026-06-01T00:00:00Z").AddDays(-1), settings.RetentionCutoff(DateTimeOffset.Parse("2026-06-01T00:00:00Z")));
    }

    [Fact]
    public async Task Application_settings_round_trip_json_values()
    {
        await using var db = NewDbContext();
        var settings = new ApplicationSettingsService(db);

        await settings.SetAsync("Test.Array", new[] { "one", "two" });

        var value = await settings.GetAsync("Test.Array", Array.Empty<string>());

        Assert.Equal(["one", "two"], value);
    }

    [Fact]
    public async Task Operational_log_cleanup_respects_disabled_setting()
    {
        await using var db = NewDbContext();
        db.OperationalLogs.Add(new OperationalLog
        {
            Timestamp = DateTimeOffset.UtcNow.AddDays(-30),
            Level = "Information",
            Message = "old"
        });
        await db.SaveChangesAsync();

        var settings = new ApplicationSettingsService(db);
        await settings.SetAsync(ApplicationSettingKeys.LoggingCleanupEnabled, false);
        var maintenance = new OperationalLogMaintenanceService(db, new OperationalLoggingSettingsProvider(settings));

        var removed = await maintenance.ClearByRetentionAsync();

        Assert.Equal(0, removed);
        Assert.Single(db.OperationalLogs);
    }

    [Fact]
    public async Task Operational_log_cleanup_removes_logs_older_than_retention()
    {
        await using var db = NewDbContext();
        db.OperationalLogs.AddRange(
            new OperationalLog { Timestamp = DateTimeOffset.UtcNow.AddDays(-10), Level = "Information", Message = "old" },
            new OperationalLog { Timestamp = DateTimeOffset.UtcNow.AddDays(-1), Level = "Information", Message = "recent" });
        await db.SaveChangesAsync();

        var settings = new ApplicationSettingsService(db);
        await settings.SetAsync(ApplicationSettingKeys.LoggingCleanupEnabled, true);
        await settings.SetAsync(ApplicationSettingKeys.LoggingRetentionDays, 7);
        var maintenance = new OperationalLogMaintenanceService(db, new OperationalLoggingSettingsProvider(settings));

        var removed = await maintenance.ClearByRetentionAsync();

        Assert.Equal(1, removed);
        Assert.Single(db.OperationalLogs);
        Assert.Equal("recent", db.OperationalLogs.Single().Message);
    }

    [Fact]
    public void Engineering_digest_model_contains_operational_settings_indexes()
    {
        using var db = NewDbContext();

        var settingsEntity = db.Model.FindEntityType(typeof(ApplicationSetting));
        var logEntity = db.Model.FindEntityType(typeof(OperationalLog));

        Assert.NotNull(settingsEntity);
        Assert.Contains(settingsEntity!.GetIndexes(), index => index.Properties.Any(property => property.Name == nameof(ApplicationSetting.Key)) && index.IsUnique);
        Assert.NotNull(logEntity);
        Assert.Contains(logEntity!.GetIndexes(), index => index.Properties.Any(property => property.Name == nameof(OperationalLog.Timestamp)));
        Assert.Contains(logEntity.GetIndexes(), index => index.Properties.Any(property => property.Name == nameof(OperationalLog.CorrelationId)));
    }

    [Fact]
    public async Task Youtube_source_normalizer_accepts_channel_ids_urls_and_feeds()
    {
        var normalizer = new YouTubeChannelSourceNormalizer(new HttpClient(new StaticHttpHandler("")));

        var raw = await normalizer.NormalizeAsync("UCrkPsvLGln62OMZRO6K-llg");
        var channelUrl = await normalizer.NormalizeAsync("https://www.youtube.com/channel/UCrkPsvLGln62OMZRO6K-llg");
        var feed = await normalizer.NormalizeAsync("https://www.youtube.com/feeds/videos.xml?channel_id=UCrkPsvLGln62OMZRO6K-llg");

        Assert.Equal(raw.YouTubeChannelId, channelUrl.YouTubeChannelId);
        Assert.Equal(raw.YouTubeChannelId, feed.YouTubeChannelId);
        Assert.Equal("https://www.youtube.com/feeds/videos.xml?channel_id=UCrkPsvLGln62OMZRO6K-llg", raw.RssFeedUrl);
    }

    [Fact]
    public async Task Youtube_source_normalizer_resolves_handle_pages()
    {
        const string html = """
        <html>
        <head><title>.NET - YouTube</title><meta itemprop="channelId" content="UCrkPsvLGln62OMZRO6K-llg"></head>
        <body></body>
        </html>
        """;
        var normalizer = new YouTubeChannelSourceNormalizer(new HttpClient(new StaticHttpHandler(html)));

        var result = await normalizer.NormalizeAsync("https://www.youtube.com/@dotnet");

        Assert.Equal("UCrkPsvLGln62OMZRO6K-llg", result.YouTubeChannelId);
        Assert.Equal(".NET - YouTube", result.Name);
    }

    private static EngineeringDigestDbContext NewDbContext()
    {
        var options = new DbContextOptionsBuilder<EngineeringDigestDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new EngineeringDigestDbContext(options);
    }

    private sealed class StaticHttpHandler(string html) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromResult(new HttpResponseMessage(System.Net.HttpStatusCode.OK)
            {
                Content = new StringContent(html)
            });
    }
}
