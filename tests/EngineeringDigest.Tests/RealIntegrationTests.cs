using System.Collections;
using System.Net.Http.Headers;
using System.Text.Json;
using EngineeringDigest.Application.Abstractions;
using EngineeringDigest.Domain.Entities;
using EngineeringDigest.Domain.Enums;
using EngineeringDigest.Infrastructure.DependencyInjection;
using EngineeringDigest.Infrastructure.Persistence;
using EngineeringDigest.Infrastructure.Transcripts;
using EngineeringDigest.Infrastructure.Llm;
using EngineeringDigest.Infrastructure.Telegram;
using EngineeringDigest.Infrastructure.YouTube;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Xunit;

namespace EngineeringDigest.Tests;

[Collection("Real integration tests")]
public sealed class RealIntegrationTests
{
    [Fact]
    public async Task Real_llm_provider_returns_parseable_classification_json()
    {
        var env = DotEnv.Load();
        if (!RealIntegrationTestsEnabled(env))
        {
            return;
        }

        var apiKey = Required(env, "LLM_API_KEY");
        var baseUrl = Required(env, "LLM_BASE_URL");
        var model = Required(env, "LLM_MODEL");

        using var httpClient = new HttpClient { BaseAddress = new Uri(baseUrl.TrimEnd('/') + "/") };
        var client = new OpenAiCompatibleLlmClient(
            httpClient,
            Options.Create(new LlmOptions
            {
                Mode = "OpenAiCompatible",
                BaseUrl = baseUrl,
                ApiKey = apiKey,
                Model = model
            }));

        var result = await client.ClassifyAsync(
            """
            Return JSON only with this exact schema:
            {"isRelevant": true, "score": 0.87, "reason": "real provider integration test"}
            """,
            CancellationToken.None);

        Assert.True(result.IsRelevant);
        Assert.InRange(result.Score, 0m, 1m);
        Assert.False(string.IsNullOrWhiteSpace(result.Reason));
    }

    [Fact]
    public async Task Telegram_bot_token_authenticates_against_http_api()
    {
        var env = DotEnv.Load();
        if (!RealIntegrationTestsEnabled(env))
        {
            return;
        }

        var token = Required(env, "TELEGRAM_BOT_TOKEN");

        using var httpClient = new HttpClient();
        using var response = await httpClient.GetAsync($"https://api.telegram.org/bot{token}/getMe", CancellationToken.None);
        var body = await response.Content.ReadAsStringAsync(CancellationToken.None);

        Assert.True(response.IsSuccessStatusCode, RedactToken(body, token));
        using var document = JsonDocument.Parse(body);
        var root = document.RootElement;
        Assert.True(root.GetProperty("ok").GetBoolean());
        Assert.True(root.GetProperty("result").GetProperty("is_bot").GetBoolean());
    }

    [Fact]
    public async Task Telegram_publisher_can_send_when_chat_id_is_configured()
    {
        var env = DotEnv.Load();
        if (!RealIntegrationTestsEnabled(env))
        {
            return;
        }

        var mode = env.GetValueOrDefault("TELEGRAM_MODE", "Fake");
        var chatId = env.GetValueOrDefault("TELEGRAM_CHAT_ID");
        if (!string.Equals(mode, "Real", StringComparison.OrdinalIgnoreCase) || string.IsNullOrWhiteSpace(chatId))
        {
            return;
        }

        using var httpClient = new HttpClient();
        var publisher = new TelegramPublisher(
            httpClient,
            Options.Create(new TelegramOptions
            {
                Mode = "Real",
                BotToken = Required(env, "TELEGRAM_BOT_TOKEN"),
                ChatId = chatId
            }));

        var messageId = await publisher.PublishAsync(
            "Engineering Digest integration test",
            $"Telegram smoke test at {DateTimeOffset.UtcNow:O}",
            CancellationToken.None);

        Assert.False(string.IsNullOrWhiteSpace(messageId));
    }

    [Fact]
    public async Task Real_youtube_rss_discovery_returns_videos()
    {
        var env = DotEnv.Load();
        if (!RealIntegrationTestsEnabled(env))
        {
            return;
        }

        using var httpClient = new HttpClient();
        var client = new YouTubeRssClient(
            httpClient,
            Options.Create(new YouTubeOptions { Mode = "Real" }));

        var videos = await client.GetLatestVideosAsync(NickChapsasRssFeedUrl, CancellationToken.None);

        Assert.NotEmpty(videos);
        Assert.All(videos, video =>
        {
            Assert.False(string.IsNullOrWhiteSpace(video.YouTubeVideoId));
            Assert.False(string.IsNullOrWhiteSpace(video.Title));
            Assert.StartsWith("https://", video.Url, StringComparison.OrdinalIgnoreCase);
        });
    }

    [Fact]
    public async Task Real_discovered_video_can_be_transcribed_and_turned_into_article_with_real_llm()
    {
        var env = DotEnv.Load();
        if (!RealIntegrationTestsEnabled(env))
        {
            return;
        }

        var transcriptBaseUrl = env.GetValueOrDefault("TRANSCRIPT_BASE_URL", "http://localhost:8081");
        var llmBaseUrl = Required(env, "LLM_BASE_URL");
        var llmApiKey = Required(env, "LLM_API_KEY");
        var llmModel = Required(env, "LLM_MODEL");

        using var timeout = new CancellationTokenSource(TimeSpan.FromMinutes(4));
        using var rssHttpClient = new HttpClient();
        var rssClient = new YouTubeRssClient(
            rssHttpClient,
            Options.Create(new YouTubeOptions { Mode = "Real" }));

        var discoveredVideos = await rssClient.GetLatestVideosAsync(NickChapsasRssFeedUrl, timeout.Token);
        Assert.NotEmpty(discoveredVideos);

        using var transcriptHttpClient = new HttpClient { BaseAddress = new Uri(transcriptBaseUrl.TrimEnd('/') + "/") };
        var transcriptClient = new TranscriptClient(
            transcriptHttpClient,
            Options.Create(new TranscriptOptions
            {
                Mode = "Real",
                BaseUrl = transcriptBaseUrl
            }));

        var transcript = string.Empty;
        var selectedTitle = string.Empty;
        foreach (var discoveredVideo in discoveredVideos.Take(5))
        {
            try
            {
                transcript = await transcriptClient.GetTranscriptAsync(discoveredVideo.YouTubeVideoId, timeout.Token);
                selectedTitle = discoveredVideo.Title;
                if (transcript.Length >= 200)
                {
                    break;
                }
            }
            catch (HttpRequestException)
            {
                continue;
            }
        }

        if (transcript.Length < 200)
        {
            var fallbackVideoId = env.GetValueOrDefault("TRANSCRIPT_TEST_VIDEO_ID", "dQw4w9WgXcQ");
            transcript = await transcriptClient.GetTranscriptAsync(fallbackVideoId, timeout.Token);
            selectedTitle = $"Configured transcript test video {fallbackVideoId}";
        }

        Assert.True(transcript.Length >= 200, "No transcript was available from discovered videos or the configured fallback video.");

        using var llmHttpClient = new HttpClient { BaseAddress = new Uri(llmBaseUrl.TrimEnd('/') + "/") };
        var llmClient = new OpenAiCompatibleLlmClient(
            llmHttpClient,
            Options.Create(new LlmOptions
            {
                Mode = "OpenAiCompatible",
                BaseUrl = llmBaseUrl,
                ApiKey = llmApiKey,
                Model = llmModel
            }));

        var classification = await llmClient.ClassifyAsync(
            $$"""
            Classify whether this video is useful for .NET, ASP.NET Core, backend, architecture, or DevOps engineers.
            Return JSON only: {"isRelevant": true|false, "score": 0.0-1.0, "reason": "short reason"}.

            Title: {{selectedTitle}}
            Transcript: {{transcript[..Math.Min(transcript.Length, 4000)]}}
            """,
            timeout.Token);

        Assert.InRange(classification.Score, 0m, 1m);
        Assert.False(string.IsNullOrWhiteSpace(classification.Reason));

        var article = await llmClient.GenerateArticleAsync(
            $$"""
            Write a practical Persian engineering article from this transcript.
            Keep technical terms in English. Avoid hype and unsupported claims.
            Return JSON only: {"title":"Persian title","summary":"Persian summary","contentMarkdown":"markdown article"}.

            Title: {{selectedTitle}}
            Transcript: {{transcript[..Math.Min(transcript.Length, 6000)]}}
            """,
            timeout.Token);

        Assert.False(string.IsNullOrWhiteSpace(article.Title));
        Assert.False(string.IsNullOrWhiteSpace(article.Summary));
        Assert.Contains("#", article.ContentMarkdown, StringComparison.Ordinal);
        Assert.True(article.ContentMarkdown.Length > 500, "Generated article should contain substantial markdown content.");
    }

    [Fact]
    public async Task Real_e2e_workflow_persists_article_and_manually_publishes_to_telegram()
    {
        var env = DotEnv.Load();
        if (!RealIntegrationTestsEnabled(env))
        {
            return;
        }

        Assert.Equal("Real", Required(env, "TELEGRAM_MODE"), ignoreCase: true);
        _ = Required(env, "TELEGRAM_BOT_TOKEN");
        _ = Required(env, "TELEGRAM_CHAT_ID");

        await using var provider = CreateRealServiceProvider(env);
        await using var scope = provider.CreateAsyncScope();
        var services = scope.ServiceProvider;

        using var timeout = new CancellationTokenSource(TimeSpan.FromMinutes(6));
        await services.GetRequiredService<DbInitializer>().InitializeAsync(timeout.Token);

        var youtube = services.GetRequiredService<IYouTubeRssClient>();
        var transcriptClient = services.GetRequiredService<ITranscriptClient>();
        var llm = services.GetRequiredService<ILlmClient>();
        var qualityScorer = services.GetRequiredService<IArticleQualityScorer>();
        var telegram = services.GetRequiredService<ITelegramPublisher>();
        var db = services.GetRequiredService<EngineeringDigestDbContext>();

        var discoveredVideos = await youtube.GetLatestVideosAsync(NickChapsasRssFeedUrl, timeout.Token);
        Assert.NotEmpty(discoveredVideos);

        var selected = discoveredVideos[0];
        var transcript = await GetFirstAvailableTranscriptAsync(discoveredVideos.Take(5), transcriptClient, env, timeout.Token);
        Assert.True(transcript.Length >= 200, "A real transcript is required before LLM classification and article generation.");

        var classification = await llm.ClassifyAsync(
            $$"""
            Classify whether this discovered video is useful for professional .NET, ASP.NET Core, backend, architecture, or DevOps engineers.
            Return JSON only: {"isRelevant": true|false, "score": 0.0-1.0, "reason": "short reason"}.

            Title: {{selected.Title}}
            Description: {{selected.Description}}
            Transcript: {{transcript[..Math.Min(transcript.Length, 4000)]}}
            """,
            timeout.Token);

        Assert.True(classification.IsRelevant, $"The real LLM marked the discovered video as not relevant: {classification.Reason}");
        Assert.InRange(classification.Score, 0m, 1m);

        var generated = await llm.GenerateArticleAsync(
            $$"""
            Write a practical Persian engineering article from this transcript for professional developers.
            Keep technical terms in English. Avoid hype, clickbait, and unsupported claims.
            Return JSON only: {"title":"Persian title","summary":"Persian summary","contentMarkdown":"markdown article"}.

            Title: {{selected.Title}}
            Description: {{selected.Description}}
            Transcript: {{transcript[..Math.Min(transcript.Length, 6000)]}}
            """,
            timeout.Token);

        Assert.False(string.IsNullOrWhiteSpace(generated.Title));
        Assert.True(ContainsPersianText(generated.Title + generated.Summary + generated.ContentMarkdown), "The generated article must contain Persian text.");
        Assert.True(generated.ContentMarkdown.Length > 500, "Generated article should contain substantial markdown content.");

        var score = await qualityScorer.ScoreAsync(generated.Title, generated.ContentMarkdown, timeout.Token);
        var marker = Guid.CreateVersion7().ToString("N");
        var channel = new Channel
        {
            Name = $"Real E2E Channel {marker}",
            YouTubeChannelId = $"real-e2e-{marker}",
            RssFeedUrl = NickChapsasRssFeedUrl,
            IsEnabled = false
        };
        var video = new Video
        {
            YouTubeVideoId = $"e2e-{selected.YouTubeVideoId}-{marker[..16]}",
            Title = $"[E2E] {selected.Title}",
            Description = selected.Description,
            Url = selected.Url,
            PublishedAt = selected.PublishedAt,
            Channel = channel
        };
        video.MarkTranscriptReady(transcript);
        video.MarkClassified(classification.IsRelevant, classification.Score, classification.Reason);

        var article = new Article
        {
            Video = video,
            Title = $"[E2E {marker[..8]}] {generated.Title}",
            Summary = generated.Summary,
            ContentMarkdown = generated.ContentMarkdown,
            Status = ArticleStatus.PendingReview,
            PromptVersion = 1
        };
        article.ApplyQualityScore(score.TechnicalDepth, score.Relevance, score.Readability, score.PracticalValue);
        video.Article = article;
        video.MarkPendingReview();

        db.Videos.Add(video);
        await db.SaveChangesAsync(timeout.Token);

        Assert.Equal(VideoWorkflowStatus.PendingReview, video.WorkflowStatus);
        Assert.Equal(ArticleStatus.PendingReview, article.Status);
        Assert.Null(article.PublishedAt);

        article.Approve("real-e2e-test");
        video.MarkApproved();
        await db.SaveChangesAsync(timeout.Token);

        var messageId = await telegram.PublishAsync(
            article.Title,
            $"{article.ContentMarkdown}\n\n_E2E marker: {marker}_",
            timeout.Token);

        article.MarkPublished(messageId, "real-e2e-test");
        video.MarkPublished();
        await db.SaveChangesAsync(timeout.Token);

        var persisted = await db.Articles.AsNoTracking()
            .Include(x => x.Video)
            .SingleAsync(x => x.Id == article.Id, timeout.Token);

        Assert.Equal(ArticleStatus.Published, persisted.Status);
        Assert.Equal(VideoWorkflowStatus.Published, persisted.Video?.WorkflowStatus);
        Assert.False(string.IsNullOrWhiteSpace(persisted.TelegramMessageId));
        Assert.NotNull(persisted.PublishedAt);
    }

    private static string Required(IReadOnlyDictionary<string, string> env, string name)
    {
        var value = env.GetValueOrDefault(name);
        Assert.False(string.IsNullOrWhiteSpace(value), $"{name} must be set in .env for this real integration test.");
        return value!;
    }

    private static string RedactToken(string value, string token) =>
        value.Replace(token, "***", StringComparison.Ordinal);

    private static bool RealIntegrationTestsEnabled(IReadOnlyDictionary<string, string> env) =>
        string.Equals(env.GetValueOrDefault("RUN_REAL_INTEGRATION_TESTS"), "true", StringComparison.OrdinalIgnoreCase);

    private const string NickChapsasRssFeedUrl = "https://www.youtube.com/feeds/videos.xml?channel_id=UCrkPsvLGln62OMZRO6K-llg";

    private static async Task<string> GetFirstAvailableTranscriptAsync(
        IEnumerable<EngineeringDigest.Application.Videos.DiscoveredVideo> discoveredVideos,
        ITranscriptClient transcriptClient,
        IReadOnlyDictionary<string, string> env,
        CancellationToken cancellationToken)
    {
        foreach (var discoveredVideo in discoveredVideos)
        {
            try
            {
                var transcript = await transcriptClient.GetTranscriptAsync(discoveredVideo.YouTubeVideoId, cancellationToken);
                if (transcript.Length >= 200)
                {
                    return transcript;
                }
            }
            catch (HttpRequestException)
            {
            }
        }

        var fallbackVideoId = env.GetValueOrDefault("TRANSCRIPT_TEST_VIDEO_ID", "dQw4w9WgXcQ");
        return await transcriptClient.GetTranscriptAsync(fallbackVideoId, cancellationToken);
    }

    private static ServiceProvider CreateRealServiceProvider(IReadOnlyDictionary<string, string> env)
    {
        var configuration = DotEnv.BuildConfiguration(env);
        var services = new ServiceCollection();
        services.AddSingleton<IConfiguration>(configuration);
        services.AddLogging(builder => builder.AddConsole());
        services.AddEngineeringDigestInfrastructure(configuration);
        return services.BuildServiceProvider(validateScopes: true);
    }

    private static bool ContainsPersianText(string? value) =>
        !string.IsNullOrWhiteSpace(value) && value.Any(ch => ch is >= '\u0600' and <= '\u06FF');
}

[CollectionDefinition("Real integration tests", DisableParallelization = true)]
public sealed class RealIntegrationTestCollection;

internal static class DotEnv
{
    public static IReadOnlyDictionary<string, string> Load()
    {
        var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (DictionaryEntry entry in Environment.GetEnvironmentVariables())
        {
            if (entry.Key is string key && entry.Value is string value)
            {
                values[key] = value;
            }
        }

        var file = FindEnvFile();
        if (file is null)
        {
            return values;
        }

        foreach (var line in File.ReadAllLines(file))
        {
            var trimmed = line.Trim();
            if (trimmed.Length == 0 || trimmed.StartsWith('#'))
            {
                continue;
            }

            var separator = trimmed.IndexOf('=');
            if (separator <= 0)
            {
                continue;
            }

            var key = trimmed[..separator].Trim();
            var value = trimmed[(separator + 1)..].Trim().Trim('"');
            values.TryAdd(key, value);
        }

        return values;
    }

    public static IConfigurationRoot BuildConfiguration(IReadOnlyDictionary<string, string> env)
    {
        var settings = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase)
        {
            ["ConnectionStrings:DefaultConnection"] = env.GetValueOrDefault("CONNECTIONSTRINGS__DEFAULTCONNECTION")
                ?? $"Host=localhost;Port=5432;Database={env.GetValueOrDefault("POSTGRES_DB", "engineering_digest")};Username={env.GetValueOrDefault("POSTGRES_USER", "engineering_digest")};Password={env.GetValueOrDefault("POSTGRES_PASSWORD", "change-me")}",
            ["YouTube:Mode"] = env.GetValueOrDefault("YOUTUBE_MODE", "Real"),
            ["Transcript:Mode"] = env.GetValueOrDefault("TRANSCRIPT_MODE", "Fake"),
            ["Transcript:BaseUrl"] = env.GetValueOrDefault("TRANSCRIPT_BASE_URL", "http://localhost:8081"),
            ["Llm:Mode"] = env.GetValueOrDefault("LLM_MODE", "Fake"),
            ["Llm:BaseUrl"] = env.GetValueOrDefault("LLM_BASE_URL", "https://api.openai.com/v1"),
            ["Llm:ApiKey"] = env.GetValueOrDefault("LLM_API_KEY", string.Empty),
            ["Llm:Model"] = env.GetValueOrDefault("LLM_MODEL", string.Empty),
            ["Embedding:Mode"] = env.GetValueOrDefault("EMBEDDING_MODE", "Fake"),
            ["Embedding:BaseUrl"] = env.GetValueOrDefault("EMBEDDING_BASE_URL", "https://api.openai.com/v1"),
            ["Embedding:ApiKey"] = env.GetValueOrDefault("EMBEDDING_API_KEY", string.Empty),
            ["Embedding:Model"] = env.GetValueOrDefault("EMBEDDING_MODEL", string.Empty),
            ["Embedding:Dimensions"] = env.GetValueOrDefault("EMBEDDING_DIMENSIONS", "1536"),
            ["Embedding:CloudflareAccountId"] = env.GetValueOrDefault("EMBEDDING_CLOUDFLARE_ACCOUNT_ID", string.Empty),
            ["Embedding:CloudflareApiToken"] = env.GetValueOrDefault("EMBEDDING_CLOUDFLARE_API_TOKEN", string.Empty),
            ["Telegram:Mode"] = env.GetValueOrDefault("TELEGRAM_MODE", "Fake"),
            ["Telegram:BotToken"] = env.GetValueOrDefault("TELEGRAM_BOT_TOKEN", string.Empty),
            ["Telegram:ChatId"] = env.GetValueOrDefault("TELEGRAM_CHAT_ID", string.Empty)
        };

        return new ConfigurationBuilder()
            .AddInMemoryCollection(settings)
            .Build();
    }

    private static string? FindEnvFile()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            var candidate = Path.Combine(directory.FullName, ".env");
            if (File.Exists(candidate))
            {
                return candidate;
            }

            directory = directory.Parent;
        }

        return null;
    }
}
