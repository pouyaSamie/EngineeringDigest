using System.Text.Json;
using EngineeringDigest.Application.Channels;
using EngineeringDigest.Domain.Entities;
using EngineeringDigest.Domain.EngineeringInsights;
using EngineeringDigest.Domain.Enums;
using EngineeringDigest.Infrastructure.Settings;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace EngineeringDigest.Infrastructure.Persistence;

public sealed class SeedOptions
{
    public List<SeedChannelRequest> Channels { get; set; } = [];
}

public sealed class DbInitializer(
    EngineeringDigestDbContext dbContext,
    KnowledgeDbContext knowledgeDbContext,
    IOptions<SeedOptions> seedOptions,
    ILogger<DbInitializer> logger)
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public async Task InitializeAsync(CancellationToken cancellationToken)
    {
        await dbContext.Database.MigrateAsync(cancellationToken);
        await knowledgeDbContext.Database.MigrateAsync(cancellationToken);

        foreach (var channel in seedOptions.Value.Channels)
        {
            var exists = await dbContext.Channels.AnyAsync(x => x.YouTubeChannelId == channel.YouTubeChannelId, cancellationToken);
            if (exists)
            {
                continue;
            }

            dbContext.Channels.Add(new Channel
            {
                Name = channel.Name,
                YouTubeChannelId = channel.YouTubeChannelId,
                RssFeedUrl = channel.RssFeedUrl
            });
        }

        await SeedSettingAsync(ApplicationSettingKeys.LoggingMinimumLevel, OperationalLoggingSettings.Defaults.MinimumLevel, "Minimum Serilog level controlled from the admin settings page.", cancellationToken);
        await SeedSettingAsync(ApplicationSettingKeys.LoggingRetentionDays, OperationalLoggingSettings.Defaults.RetentionDays, "Number of days to keep operational logs.", cancellationToken);
        await SeedSettingAsync(ApplicationSettingKeys.LoggingCleanupEnabled, OperationalLoggingSettings.Defaults.CleanupEnabled, "Whether scheduled operational log cleanup is enabled.", cancellationToken);
        await SeedSettingAsync(ApplicationSettingKeys.LoggingCleanupIntervalHours, OperationalLoggingSettings.Defaults.CleanupIntervalHours, "How often the worker should run operational log cleanup.", cancellationToken);
        await SeedSettingAsync(ApplicationSettingKeys.AuthenticationGoogleAllowedDomains, Array.Empty<string>(), "Google account domains allowed to sign in.", cancellationToken);
        await SeedSettingAsync(ApplicationSettingKeys.AuthenticationGoogleAdminEmails, Array.Empty<string>(), "Google account emails granted Administrator, Reviewer, and Publisher roles.", cancellationToken);
        await SeedSettingAsync(ApplicationSettingKeys.AuthenticationGoogleRoleAssignments, new Dictionary<string, string[]>(), "Explicit Google email to role mappings.", cancellationToken);

        if (!await dbContext.ProjectContexts.AnyAsync(cancellationToken))
        {
            dbContext.ProjectContexts.Add(new ProjectContext
            {
                Name = "Engineering Digest Platform",
                Description = "Default local-safe project context for Engineering Intelligence analysis.",
                Technologies = ".NET, ASP.NET Core, Blazor, PostgreSQL, Wolverine, Docker",
                BusinessCriticality = "Medium",
                IsActive = true
            });
        }

        await SeedPromptAsync(PromptTemplateKind.Classification, "Default classification", 1, """
        You evaluate software engineering videos for Persian enterprise developers.
        Return JSON only: {"isRelevant": true|false, "score": 0.0-1.0, "reason": "short English reason"}.
        High value topics: .NET, ASP.NET Core, Blazor, EF Core, PostgreSQL, Clean Architecture, DDD, CQRS, Wolverine, DevOps, observability, security, AI engineering, RAG, system design.
        Low value: drama, hype, sponsorship, product marketing, shallow opinions.

        Title: {{title}}
        Description: {{description}}
        Transcript: {{transcript}}
        """, cancellationToken);

        await SeedPromptAsync(PromptTemplateKind.ArticleGeneration, "Default Persian engineering article", 1, """
        Write a practical Persian technical article for professional .NET, ASP.NET Core, Blazor, backend, architecture, and DevOps engineers.
        Keep technical terms in English. Avoid hype, clickbait, repetition, and unsupported claims.
        The article must be educational and actionable, not a summary.
        Return JSON only: {"title":"Persian title","summary":"short Persian summary","contentMarkdown":"markdown article"}.
        Required sections: Title, Introduction, Problem Statement, Technical Explanation, Enterprise Usage, Common Mistakes, Team Recommendations, Conclusion.

        Video title: {{title}}
        Description: {{description}}
        Transcript: {{transcript}}
        """, cancellationToken);

        await SeedPromptAsync(PromptTemplateKind.ArticleGeneration, "Telegram-optimized Persian engineering post", 2, """
        Write a Persian engineering digest post for a Telegram channel targeting .NET, ASP.NET Core, backend, architecture, and DevOps professionals.

        Hard rules:
        - Language: Persian prose. Keep ALL technical terms, library names, CLI commands, type names, and code identifiers in English.
        - Tone: a senior engineer sharing one key insight — direct, opinionated, zero hype, zero filler.
        - Length: 1500–2200 characters total. One Telegram message. Cut every sentence that does not add new information.
        - Formatting: use **bold** for emphasis and section labels, `inline code` for identifiers and commands.
          Include at most ONE short code block (≤ 6 lines) and only when it shows something not explainable in prose.
        - Do NOT use markdown tables — they do not render in Telegram.
        - Do NOT write a footer, footnote, or "این مقاله بر پایه ویدیو..." sentence.

        Post structure — keep each section to 1–4 lines:
        **📌 خلاصه:** one punchy sentence: what this is and why engineers should care right now.
        **🔍 مشکل:** the concrete technical pain. Name specific APIs, patterns, or versions where relevant.
        **⚙️ راه‌حل:** how it is solved. Name the pattern or API. One optional short code block here if essential.
        **✅ نکات کلیدی:**
        • takeaway 1
        • takeaway 2
        • takeaway 3
        (3–4 actionable bullet points only)
        **⚠️ اشتباه رایج:** 1–2 pitfalls engineers actually hit — be specific.
        **💡 توصیه تیمی:** one concrete action a .NET/backend team can take today.
        #hashtag1 #hashtag2 #hashtag3 (3–5 hashtags matching the topic, e.g. #dotnet #aspnetcore #architecture)

        Return JSON only:
        {"title":"Persian title (max 70 chars)","summary":"one-line Persian summary","contentMarkdown":"the full post"}

        Video title: {{title}}
        Description: {{description}}
        Transcript: {{transcript}}
        """, cancellationToken);

        await SeedPromptAsync(PromptTemplateKind.ArticleRegeneration, "Default article regeneration", 1, """
        Regenerate the Persian engineering article using a more practical, implementation-focused style.
        Preserve technical accuracy, keep technical terms in English, and avoid hype.
        Return JSON only: {"title":"Persian title","summary":"short Persian summary","contentMarkdown":"markdown article"}.

        Video title: {{title}}
        Description: {{description}}
        Transcript: {{transcript}}
        """, cancellationToken);

        await SeedPromptAsync(PromptTemplateKind.ArticleRegeneration, "Telegram-optimized rewrite", 2, """
        Rewrite the Persian engineering Telegram post to be sharper and more concrete.

        Goals:
        - Replace vague claims with specific version numbers, API names, config values, or benchmark data when the transcript supports them.
        - Remove every sentence that does not add new information compared to the previous sentence.
        - Strengthen the **⚙️ راه‌حل** section: show exactly how to apply the solution, not just that it exists.
        - If the original is over 2200 characters, cut the least-informative parts first.

        Keep all formatting rules from the original:
        Persian prose, English technical terms, **bold** emoji section labels, • bullet points,
        at most one short code block (≤ 6 lines), hashtags at the end, no tables, no footer.
        Target: 1500–2200 characters, single Telegram message.

        Return JSON only:
        {"title":"Persian title (max 70 chars)","summary":"one-line Persian summary","contentMarkdown":"the rewritten post"}

        Video title: {{title}}
        Description: {{description}}
        Transcript: {{transcript}}
        """, cancellationToken);

        await SeedPromptAsync(PromptTemplateKind.QualityScoring, "Default quality scoring", 1, """
        Score this Persian technical article from 0 to 10 for each criterion.
        Return JSON only: {"technicalDepth":0-10,"relevance":0-10,"readability":0-10,"practicalValue":0-10,"reason":"short English reason"}.
        Prefer actionable enterprise .NET, ASP.NET Core, Blazor, backend, architecture, DevOps, security, and observability content.

        Title: {{title}}
        Content: {{content}}
        """, cancellationToken);

        await SeedPromptAsync(PromptTemplateKind.ProjectImpactAnalysis, "Default project impact analysis", 1, """
        Analyze whether this approved knowledge article affects the project.
        Return practical engineering impact only; do not create work items automatically.

        Project: {{project}}
        Technologies: {{technologies}}
        Article: {{articleTitle}}
        Category: {{articleCategory}}
        Summary: {{articleSummary}}
        Body: {{articleBody}}
        """, cancellationToken);

        await SeedPromptAsync(PromptTemplateKind.TechnologyTrendDetection, "Default technology trend detection", 1, """
        Detect whether this topic is a useful technology trend for engineering planning.

        Category: {{category}}
        Article count: {{articleCount}}
        Titles:
        {{titles}}
        """, cancellationToken);

        await SeedPromptAsync(PromptTemplateKind.KnowledgeGapDetection, "Default knowledge gap detection", 1, """
        Identify the risk of missing internal knowledge for this project topic.

        Project: {{project}}
        Technologies: {{technologies}}
        Missing category: {{category}}
        """, cancellationToken);

        await SeedPromptAsync(PromptTemplateKind.TechnicalDebtSignalDetection, "Default technical debt signal detection", 1, """
        Detect actionable technical debt, migration, deprecation, or operational risk signals.

        Project: {{project}}
        Technologies: {{technologies}}
        Article: {{articleTitle}}
        Summary: {{articleSummary}}
        Body: {{articleBody}}
        """, cancellationToken);

        await SeedPromptAsync(PromptTemplateKind.BacklogSuggestion, "Default backlog suggestion", 1, """
        Draft an internal backlog suggestion for review only. Do not imply it has already been approved.

        Project: {{project}}
        Insight: {{insightTitle}}
        Summary: {{insightSummary}}
        Recommendation: {{recommendation}}
        """, cancellationToken);

        await SeedPromptAsync(PromptTemplateKind.EngineeringWeeklyReport, "Default weekly engineering intelligence report", 1, """
        Prepare a weekly engineering intelligence report from reviewed and pending insights.

        Week start: {{weekStart}}
        Insights:
        {{insights}}
        """, cancellationToken);

        await dbContext.SaveChangesAsync(cancellationToken);
        logger.LogInformation("Database initialized and seed data applied.");
    }

    private async Task SeedPromptAsync(PromptTemplateKind kind, string name, int version, string template, CancellationToken cancellationToken)
    {
        var exists = await dbContext.PromptTemplates.AnyAsync(x => x.Kind == kind && x.Version == version, cancellationToken);
        if (exists)
        {
            return;
        }

        dbContext.PromptTemplates.Add(new PromptTemplate
        {
            Kind = kind,
            Name = name,
            Version = version,
            Template = template,
            IsActive = true
        });
    }

    private async Task SeedSettingAsync<T>(string key, T value, string description, CancellationToken cancellationToken)
    {
        var exists = await dbContext.ApplicationSettings.AnyAsync(x => x.Key == key, cancellationToken);
        if (exists)
        {
            return;
        }

        dbContext.ApplicationSettings.Add(new ApplicationSetting
        {
            Key = key,
            ValueJson = JsonSerializer.Serialize(value, JsonOptions),
            Description = description
        });
    }
}
