namespace EngineeringDigest.Application.EngineeringIntelligence;

public sealed record EngineeringInsightScores(decimal Severity, decimal Confidence, decimal Impact);

public sealed record AzureDevOpsWorkItemRequest(
    string Title,
    string Description,
    string AcceptanceCriteria,
    string Priority);

public sealed record AzureDevOpsWorkItemResult(string WorkItemId, bool IsFake);

public interface IEngineeringInsightScoringService
{
    EngineeringInsightScores Score(string title, string evidence, string projectTechnologies);
}

public interface IEngineeringNotificationService
{
    Task QueueInsightNotificationAsync(Guid insightId, string message, CancellationToken cancellationToken);
}

public interface IAzureDevOpsClient
{
    Task<AzureDevOpsWorkItemResult> CreateWorkItemAsync(AzureDevOpsWorkItemRequest request, CancellationToken cancellationToken);
}

public interface IEngineeringIntelligenceService
{
    Task<Guid?> AnalyzeProjectImpactAsync(Guid projectContextId, Guid knowledgeArticleId, CancellationToken cancellationToken);
    Task<int> DetectTechnologyTrendsAsync(CancellationToken cancellationToken);
    Task<int> DetectKnowledgeGapsAsync(CancellationToken cancellationToken);
    Task<int> DetectTechnicalDebtSignalsAsync(CancellationToken cancellationToken);
    Task<Guid> GenerateWeeklyReportAsync(DateOnly weekStart, CancellationToken cancellationToken);
    Task ReviewInsightAsync(Guid insightId, bool approved, string? actor, string? notes, CancellationToken cancellationToken);
    Task ReviewBacklogItemAsync(Guid backlogItemId, bool approved, string? actor, string? notes, CancellationToken cancellationToken);
    Task<string?> CreateAzureDevOpsWorkItemAsync(Guid backlogItemId, CancellationToken cancellationToken);
}
