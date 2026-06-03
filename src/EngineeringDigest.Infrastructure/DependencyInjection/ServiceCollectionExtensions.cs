using EngineeringDigest.Application.Abstractions;
using EngineeringDigest.Application.EngineeringIntelligence;
using EngineeringDigest.Application.Knowledge;
using EngineeringDigest.Infrastructure.Articles;
using EngineeringDigest.Infrastructure.EngineeringIntelligence;
using EngineeringDigest.Infrastructure.Health;
using EngineeringDigest.Infrastructure.Knowledge;
using EngineeringDigest.Infrastructure.Llm;
using EngineeringDigest.Infrastructure.Operations;
using EngineeringDigest.Infrastructure.Persistence;
using EngineeringDigest.Infrastructure.Prompts;
using EngineeringDigest.Infrastructure.Observability;
using EngineeringDigest.Infrastructure.Settings;
using EngineeringDigest.Infrastructure.Telegram;
using EngineeringDigest.Infrastructure.Transcripts;
using EngineeringDigest.Infrastructure.YouTube;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Polly;
using Polly.Extensions.Http;

namespace EngineeringDigest.Infrastructure.DependencyInjection;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddEngineeringDigestInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<SeedOptions>(configuration.GetSection("Seed"));
        services.Configure<LlmOptions>(configuration.GetSection("Llm"));
        services.Configure<TranscriptOptions>(configuration.GetSection("Transcript"));
        services.Configure<TelegramOptions>(configuration.GetSection("Telegram"));
        services.Configure<EmbeddingOptions>(configuration.GetSection("Embedding"));
        services.Configure<AzureDevOpsOptions>(configuration.GetSection("AzureDevOps"));
        services.Configure<YouTubeOptions>(configuration.GetSection("YouTube"));

        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("ConnectionStrings:DefaultConnection is required.");

        services.AddDbContext<EngineeringDigestDbContext>(options =>
            options.UseNpgsql(connectionString, npgsql =>
                npgsql.MigrationsHistoryTable("__EFMigrationsHistory_Content")));
        services.AddDbContextFactory<EngineeringDigestDbContext>(options =>
            options.UseNpgsql(connectionString, npgsql =>
                npgsql.MigrationsHistoryTable("__EFMigrationsHistory_Content")));

        services.AddDbContext<KnowledgeDbContext>(options =>
            options.UseNpgsql(connectionString, npgsql =>
                npgsql.MigrationsHistoryTable("__EFMigrationsHistory_Knowledge")));

        services.AddScoped<DbInitializer>();
        services.AddSingleton<EngineeringDigestMetrics>();
        services.AddScoped<IApplicationSettingsService, ApplicationSettingsService>();
        services.AddScoped<OperationalLoggingSettingsProvider>();
        services.AddScoped<IOperationalLogMaintenanceService, OperationalLogMaintenanceService>();
        services.AddHostedService<OperationalLoggingSettingsRefreshService>();
        services.AddScoped<IPromptTemplateProvider, PromptTemplateProvider>();
        services.AddScoped<IArticleQualityScorer, LlmArticleQualityScorer>();
        services.AddScoped<IKnowledgeStore, PostgresKnowledgeStore>();
        services.AddScoped<IKnowledgeService, KnowledgeService>();
        services.AddScoped<IRagService, RagService>();
        services.AddScoped<IEngineeringIntelligenceService, EngineeringIntelligenceService>();
        services.AddScoped<IEngineeringInsightScoringService, EngineeringInsightScoringService>();
        services.AddScoped<IEngineeringNotificationService, EngineeringNotificationService>();
        services.AddSingleton<IAzureDevOpsClient, FakeAzureDevOpsClient>();
        services.AddHttpClient<IYouTubeRssClient, YouTubeRssClient>()
            .AddPolicyHandler(GetRetryPolicy());
        services.AddHttpClient<IYouTubeChannelSourceNormalizer, YouTubeChannelSourceNormalizer>()
            .AddPolicyHandler(GetRetryPolicy());
        services.AddHttpClient<ITranscriptClient, TranscriptClient>((provider, client) =>
        {
            var options = provider.GetRequiredService<Microsoft.Extensions.Options.IOptions<TranscriptOptions>>().Value;
            client.BaseAddress = new Uri(EnsureTrailingSlash(options.BaseUrl));
        }).AddPolicyHandler(GetRetryPolicy());
        services.AddHttpClient<ILlmClient, OpenAiCompatibleLlmClient>((provider, client) =>
        {
            var options = provider.GetRequiredService<Microsoft.Extensions.Options.IOptions<LlmOptions>>().Value;
            client.BaseAddress = new Uri(EnsureTrailingSlash(options.BaseUrl));
        }).AddPolicyHandler(GetRetryPolicy());
        services.AddHttpClient<IEmbeddingProvider, OpenAiCompatibleEmbeddingProvider>((provider, client) =>
        {
            var options = provider.GetRequiredService<Microsoft.Extensions.Options.IOptions<EmbeddingOptions>>().Value;
            var baseUrl = string.Equals(options.Mode, "CloudflareWorkersAi", StringComparison.OrdinalIgnoreCase)
                ? CloudflareWorkersAiBaseUrl(options)
                : options.BaseUrl;
            client.BaseAddress = new Uri(EnsureTrailingSlash(baseUrl));
        }).AddPolicyHandler(GetRetryPolicy());
        services.AddHttpClient<ITelegramPublisher, TelegramPublisher>()
            .AddPolicyHandler(GetRetryPolicy());

        services.AddHttpClient<TranscriptServiceHealthCheck>();
        services.AddHttpClient<LlmProviderHealthCheck>();
        services.AddHealthChecks()
            .AddCheck<PostgresHealthCheck>("postgresql")
            .AddCheck<TranscriptServiceHealthCheck>("transcript-service")
            .AddCheck<LlmProviderHealthCheck>("llm-provider");

        return services;
    }

    private static IAsyncPolicy<HttpResponseMessage> GetRetryPolicy() =>
        HttpPolicyExtensions
            .HandleTransientHttpError()
            .Or<TaskCanceledException>()
            .WaitAndRetryAsync(
                retryCount: 3,
                sleepDurationProvider: retryAttempt => TimeSpan.FromSeconds(Math.Pow(2, retryAttempt)));

    private static string EnsureTrailingSlash(string value) => value.TrimEnd('/') + "/";

    private static string CloudflareWorkersAiBaseUrl(EmbeddingOptions options)
    {
        if (string.IsNullOrWhiteSpace(options.CloudflareAccountId))
        {
            throw new InvalidOperationException("Embedding:CloudflareAccountId must be configured when Embedding:Mode is CloudflareWorkersAi.");
        }

        return $"https://api.cloudflare.com/client/v4/accounts/{options.CloudflareAccountId}/ai/v1";
    }
}
