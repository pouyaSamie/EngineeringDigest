using System.Text;
using EngineeringDigest.Application.Abstractions;
using EngineeringDigest.Application.EngineeringIntelligence;
using EngineeringDigest.Domain.EngineeringInsights;
using EngineeringDigest.Domain.Enums;
using EngineeringDigest.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace EngineeringDigest.Infrastructure.EngineeringIntelligence;

public sealed class EngineeringIntelligenceService(
    EngineeringDigestDbContext dbContext,
    KnowledgeDbContext knowledgeDbContext,
    IPromptTemplateProvider promptTemplateProvider,
    IEngineeringInsightScoringService scoringService,
    IEngineeringNotificationService notificationService,
    IAzureDevOpsClient azureDevOpsClient,
    IOptions<AzureDevOpsOptions> azureDevOpsOptions,
    ILogger<EngineeringIntelligenceService> logger) : IEngineeringIntelligenceService
{
    private static readonly string[] DefaultCategories = ["EF Core", "ASP.NET Core", "Architecture", "Security", "Performance", "AI", "DevOps"];
    private static readonly string[] DebtTerms = ["legacy", "deprecated", "migration", "refactor", "technical debt", "breaking change", "outdated", "performance issue"];

    public async Task<Guid?> AnalyzeProjectImpactAsync(Guid projectContextId, Guid knowledgeArticleId, CancellationToken cancellationToken)
    {
        var project = await dbContext.ProjectContexts.FirstOrDefaultAsync(x => x.Id == projectContextId && x.IsActive, cancellationToken);
        var article = await knowledgeDbContext.KnowledgeArticles.AsNoTracking()
            .Include(x => x.Category)
            .FirstOrDefaultAsync(x => x.Id == knowledgeArticleId, cancellationToken);

        if (project is null || article is null)
        {
            return null;
        }

        var template = await promptTemplateProvider.GetActiveTemplateAsync(PromptTemplateKind.ProjectImpactAnalysis, cancellationToken);
        var evidence = promptTemplateProvider.Render(template, new Dictionary<string, string?>
        {
            ["project"] = project.Name,
            ["technologies"] = project.Technologies,
            ["articleTitle"] = article.Title,
            ["articleSummary"] = article.Summary,
            ["articleCategory"] = article.Category?.Name,
            ["articleBody"] = article.BodyMarkdown[..Math.Min(article.BodyMarkdown.Length, 3000)]
        });

        var title = $"Project impact: {article.Title}";
        var summary = $"Assess whether {article.Title} changes implementation or operational decisions for {project.Name}.";
        var recommendation = "Review the article against the project stack, decide whether a spike is warranted, and record the outcome in the backlog only after review.";
        var insight = await CreateInsightAsync(project, knowledgeArticleId, EngineeringInsightType.ProjectImpact, title, summary, evidence, recommendation, template.Version, cancellationToken);
        return insight?.Id ?? await ExistingInsightIdAsync(project.Id, knowledgeArticleId, EngineeringInsightType.ProjectImpact, title, cancellationToken);
    }

    public async Task<int> DetectTechnologyTrendsAsync(CancellationToken cancellationToken)
    {
        var project = await GetOrCreateDefaultProjectContextAsync(cancellationToken);
        var template = await promptTemplateProvider.GetActiveTemplateAsync(PromptTemplateKind.TechnologyTrendDetection, cancellationToken);
        var articles = await knowledgeDbContext.KnowledgeArticles.AsNoTracking()
            .Include(x => x.Category)
            .OrderByDescending(x => x.CreatedAt)
            .Take(200)
            .ToListAsync(cancellationToken);

        var created = 0;
        foreach (var group in articles.GroupBy(x => x.Category?.Name ?? "Uncategorized").Where(x => x.Count() >= 1).Take(8))
        {
            var titles = string.Join("\n", group.Select(x => "- " + x.Title).Take(10));
            var evidence = promptTemplateProvider.Render(template, new Dictionary<string, string?>
            {
                ["category"] = group.Key,
                ["articleCount"] = group.Count().ToString(System.Globalization.CultureInfo.InvariantCulture),
                ["titles"] = titles
            });
            var title = $"Technology trend: {group.Key}";
            var summary = $"{group.Count()} approved knowledge article(s) indicate recurring interest in {group.Key}.";
            var recommendation = "Review whether the team needs standards, examples, or enablement material for this trend.";
            if (await CreateInsightAsync(project, null, EngineeringInsightType.TechnologyTrend, title, summary, evidence, recommendation, template.Version, cancellationToken) is not null)
            {
                created++;
            }
        }

        return created;
    }

    public async Task<int> DetectKnowledgeGapsAsync(CancellationToken cancellationToken)
    {
        var project = await GetOrCreateDefaultProjectContextAsync(cancellationToken);
        var template = await promptTemplateProvider.GetActiveTemplateAsync(PromptTemplateKind.KnowledgeGapDetection, cancellationToken);
        var articleCounts = await knowledgeDbContext.KnowledgeArticles.AsNoTracking()
            .Include(x => x.Category)
            .ToListAsync(cancellationToken);

        var created = 0;
        foreach (var category in DefaultCategories)
        {
            var count = articleCounts.Count(x => string.Equals(x.Category?.Name, category, StringComparison.OrdinalIgnoreCase));
            if (count > 0)
            {
                continue;
            }

            var evidence = promptTemplateProvider.Render(template, new Dictionary<string, string?>
            {
                ["project"] = project.Name,
                ["technologies"] = project.Technologies,
                ["category"] = category
            });
            var title = $"Knowledge gap: {category}";
            var summary = $"No approved knowledge articles currently cover {category}.";
            var recommendation = "Prioritize source discovery or authoring for this topic before depending on RAG answers in this area.";
            if (await CreateInsightAsync(project, null, EngineeringInsightType.KnowledgeGap, title, summary, evidence, recommendation, template.Version, cancellationToken) is not null)
            {
                created++;
            }
        }

        return created;
    }

    public async Task<int> DetectTechnicalDebtSignalsAsync(CancellationToken cancellationToken)
    {
        var project = await GetOrCreateDefaultProjectContextAsync(cancellationToken);
        var template = await promptTemplateProvider.GetActiveTemplateAsync(PromptTemplateKind.TechnicalDebtSignalDetection, cancellationToken);
        var articles = await knowledgeDbContext.KnowledgeArticles.AsNoTracking()
            .OrderByDescending(x => x.CreatedAt)
            .Take(200)
            .ToListAsync(cancellationToken);

        var created = 0;
        foreach (var article in articles.Where(ContainsDebtSignal).Take(20))
        {
            var evidence = promptTemplateProvider.Render(template, new Dictionary<string, string?>
            {
                ["project"] = project.Name,
                ["technologies"] = project.Technologies,
                ["articleTitle"] = article.Title,
                ["articleSummary"] = article.Summary,
                ["articleBody"] = article.BodyMarkdown[..Math.Min(article.BodyMarkdown.Length, 3000)]
            });
            var title = $"Technical debt signal: {article.Title}";
            var summary = $"The article contains migration, refactoring, deprecation, or operational-risk signals relevant to engineering debt review.";
            var recommendation = "Validate whether the signal applies to current systems and create a backlog item only after review.";
            if (await CreateInsightAsync(project, article.Id, EngineeringInsightType.TechnicalDebt, title, summary, evidence, recommendation, template.Version, cancellationToken) is not null)
            {
                created++;
            }
        }

        return created;
    }

    public async Task<Guid> GenerateWeeklyReportAsync(DateOnly weekStart, CancellationToken cancellationToken)
    {
        var existing = await dbContext.WeeklyEngineeringIntelligenceReports.FirstOrDefaultAsync(x => x.WeekStart == weekStart, cancellationToken);
        if (existing is not null)
        {
            return existing.Id;
        }

        var weekEnd = weekStart.AddDays(7).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        var start = weekStart.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        var insights = await dbContext.EngineeringInsights.AsNoTracking()
            .Where(x => x.CreatedAt >= start && x.CreatedAt < weekEnd)
            .OrderByDescending(x => x.ImpactScore)
            .ThenByDescending(x => x.ConfidenceScore)
            .ToListAsync(cancellationToken);
        var template = await promptTemplateProvider.GetActiveTemplateAsync(PromptTemplateKind.EngineeringWeeklyReport, cancellationToken);
        var input = string.Join("\n", insights.Select(x => $"- [{x.Type}] {x.Title}: {x.Summary}"));
        var renderedPrompt = promptTemplateProvider.Render(template, new Dictionary<string, string?>
        {
            ["weekStart"] = weekStart.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture),
            ["insights"] = input
        });

        var content = BuildWeeklyReportMarkdown(weekStart, insights, renderedPrompt);
        var report = new WeeklyEngineeringIntelligenceReport
        {
            WeekStart = weekStart,
            Title = $"Engineering Intelligence - {weekStart:yyyy-MM-dd}",
            ContentMarkdown = content,
            TrendsSummary = SummaryFor(insights, EngineeringInsightType.TechnologyTrend),
            KnowledgeGapsSummary = SummaryFor(insights, EngineeringInsightType.KnowledgeGap),
            TechnicalDebtSummary = SummaryFor(insights, EngineeringInsightType.TechnicalDebt),
            PromptVersion = template.Version
        };
        dbContext.WeeklyEngineeringIntelligenceReports.Add(report);
        await dbContext.SaveChangesAsync(cancellationToken);
        return report.Id;
    }

    public async Task ReviewInsightAsync(Guid insightId, bool approved, string? actor, string? notes, CancellationToken cancellationToken)
    {
        var insight = await dbContext.EngineeringInsights.FirstOrDefaultAsync(x => x.Id == insightId, cancellationToken);
        if (insight is null)
        {
            return;
        }

        if (approved)
        {
            insight.Approve(actor, notes);
        }
        else
        {
            insight.Reject(actor, notes);
        }

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task ReviewBacklogItemAsync(Guid backlogItemId, bool approved, string? actor, string? notes, CancellationToken cancellationToken)
    {
        var backlogItem = await dbContext.SuggestedBacklogItems.FirstOrDefaultAsync(x => x.Id == backlogItemId, cancellationToken);
        if (backlogItem is null)
        {
            return;
        }

        if (approved)
        {
            backlogItem.Approve(actor, notes);
        }
        else
        {
            backlogItem.Reject(actor, notes);
        }

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<string?> CreateAzureDevOpsWorkItemAsync(Guid backlogItemId, CancellationToken cancellationToken)
    {
        var options = azureDevOpsOptions.Value;
        if (!options.EnableWorkItemCreation)
        {
            logger.LogInformation("Azure DevOps work item creation is disabled. Backlog item {BacklogItemId} was not exported.", backlogItemId);
            return null;
        }

        var backlogItem = await dbContext.SuggestedBacklogItems
            .Include(x => x.EngineeringInsight)
            .FirstOrDefaultAsync(x => x.Id == backlogItemId, cancellationToken);
        if (backlogItem is null || backlogItem.Status != SuggestedBacklogItemStatus.Approved)
        {
            return null;
        }

        var result = await azureDevOpsClient.CreateWorkItemAsync(new AzureDevOpsWorkItemRequest(
            backlogItem.Title,
            backlogItem.Description,
            backlogItem.AcceptanceCriteria,
            backlogItem.Priority), cancellationToken);

        backlogItem.MarkCreatedInAzureDevOps(result.WorkItemId);
        await dbContext.SaveChangesAsync(cancellationToken);
        return result.WorkItemId;
    }

    private async Task<EngineeringInsight?> CreateInsightAsync(
        ProjectContext project,
        Guid? knowledgeArticleId,
        EngineeringInsightType type,
        string title,
        string summary,
        string evidence,
        string recommendation,
        int promptVersion,
        CancellationToken cancellationToken)
    {
        var exists = await dbContext.EngineeringInsights.AnyAsync(
            x => x.ProjectContextId == project.Id && x.KnowledgeArticleId == knowledgeArticleId && x.Type == type && x.Title == title,
            cancellationToken);
        if (exists)
        {
            return null;
        }

        var scores = scoringService.Score(title, evidence, project.Technologies);
        var insight = new EngineeringInsight
        {
            ProjectContextId = project.Id,
            KnowledgeArticleId = knowledgeArticleId,
            Type = type,
            Title = title,
            Summary = summary,
            Evidence = evidence,
            Recommendation = recommendation,
            PromptVersion = promptVersion
        };
        insight.ApplyScores(scores.Severity, scores.Confidence, scores.Impact);
        dbContext.EngineeringInsights.Add(insight);
        await dbContext.SaveChangesAsync(cancellationToken);

        await AddBacklogSuggestionAsync(insight, project, cancellationToken);
        await notificationService.QueueInsightNotificationAsync(insight.Id, $"New engineering insight pending review: {insight.Title}", cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
        return insight;
    }

    private async Task AddBacklogSuggestionAsync(EngineeringInsight insight, ProjectContext project, CancellationToken cancellationToken)
    {
        var template = await promptTemplateProvider.GetActiveTemplateAsync(PromptTemplateKind.BacklogSuggestion, cancellationToken);
        var description = promptTemplateProvider.Render(template, new Dictionary<string, string?>
        {
            ["project"] = project.Name,
            ["insightTitle"] = insight.Title,
            ["insightSummary"] = insight.Summary,
            ["recommendation"] = insight.Recommendation
        });
        dbContext.SuggestedBacklogItems.Add(new SuggestedBacklogItem
        {
            EngineeringInsightId = insight.Id,
            Title = $"Review: {insight.Title}",
            Description = description,
            AcceptanceCriteria = "- Impact is validated by the responsible team\n- Decision is recorded\n- Follow-up implementation tasks are created only when approved",
            Priority = insight.ImpactScore >= 0.8m ? "High" : "Medium"
        });
    }

    private async Task<Guid?> ExistingInsightIdAsync(Guid projectContextId, Guid? knowledgeArticleId, EngineeringInsightType type, string title, CancellationToken cancellationToken) =>
        await dbContext.EngineeringInsights
            .Where(x => x.ProjectContextId == projectContextId && x.KnowledgeArticleId == knowledgeArticleId && x.Type == type && x.Title == title)
            .Select(x => (Guid?)x.Id)
            .FirstOrDefaultAsync(cancellationToken);

    private async Task<ProjectContext> GetOrCreateDefaultProjectContextAsync(CancellationToken cancellationToken)
    {
        var project = await dbContext.ProjectContexts.FirstOrDefaultAsync(x => x.IsActive, cancellationToken);
        if (project is not null)
        {
            return project;
        }

        project = new ProjectContext
        {
            Name = "Engineering Digest Platform",
            Description = "Default internal project context for engineering intelligence.",
            Technologies = ".NET, ASP.NET Core, Blazor, PostgreSQL, Wolverine, Docker",
            BusinessCriticality = "Medium",
            IsActive = true
        };
        dbContext.ProjectContexts.Add(project);
        await dbContext.SaveChangesAsync(cancellationToken);
        return project;
    }

    private static bool ContainsDebtSignal(EngineeringDigest.Domain.Knowledge.KnowledgeArticle article)
    {
        var text = $"{article.Title} {article.Summary} {article.BodyMarkdown}";
        return DebtTerms.Any(term => text.Contains(term, StringComparison.OrdinalIgnoreCase));
    }

    private static string BuildWeeklyReportMarkdown(DateOnly weekStart, IReadOnlyList<EngineeringInsight> insights, string renderedPrompt)
    {
        var builder = new StringBuilder()
            .AppendLine($"# Engineering Intelligence - {weekStart:yyyy-MM-dd}")
            .AppendLine()
            .AppendLine("## High Impact Items");
        foreach (var insight in insights.OrderByDescending(x => x.ImpactScore).Take(10))
        {
            builder.AppendLine($"- **{insight.Title}** ({insight.Type}, impact {insight.ImpactScore:0.00}): {insight.Summary}");
        }

        builder.AppendLine()
            .AppendLine("## Prompt Context")
            .AppendLine(renderedPrompt[..Math.Min(renderedPrompt.Length, 2000)]);
        return builder.ToString();
    }

    private static string SummaryFor(IEnumerable<EngineeringInsight> insights, EngineeringInsightType type) =>
        string.Join("; ", insights.Where(x => x.Type == type).Take(5).Select(x => x.Title));
}
