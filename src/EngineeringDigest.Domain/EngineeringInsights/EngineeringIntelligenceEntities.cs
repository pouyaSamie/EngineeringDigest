using EngineeringDigest.Domain.Enums;
using EngineeringDigest.Domain.SeedWork;

namespace EngineeringDigest.Domain.EngineeringInsights;

public sealed class ProjectContext : AuditableEntity
{
    public required string Name { get; set; }
    public string? Description { get; set; }
    public string? RepositoryUrl { get; set; }
    public string Technologies { get; set; } = string.Empty;
    public string BusinessCriticality { get; set; } = "Medium";
    public bool IsActive { get; set; } = true;
    public ICollection<EngineeringInsight> Insights { get; set; } = new List<EngineeringInsight>();
}

public sealed class EngineeringInsight : AuditableEntity
{
    public Guid ProjectContextId { get; set; }
    public ProjectContext? ProjectContext { get; set; }
    public Guid? KnowledgeArticleId { get; set; }
    public EngineeringInsightType Type { get; set; }
    public EngineeringInsightStatus Status { get; set; } = EngineeringInsightStatus.PendingReview;
    public required string Title { get; set; }
    public required string Summary { get; set; }
    public required string Evidence { get; set; }
    public required string Recommendation { get; set; }
    public decimal SeverityScore { get; set; }
    public decimal ConfidenceScore { get; set; }
    public decimal ImpactScore { get; set; }
    public int? PromptVersion { get; set; }
    public string? ReviewedBy { get; set; }
    public DateTimeOffset? ReviewedAt { get; set; }
    public string? ReviewNotes { get; set; }
    public ICollection<SuggestedBacklogItem> SuggestedBacklogItems { get; set; } = new List<SuggestedBacklogItem>();
    public ICollection<EngineeringNotification> Notifications { get; set; } = new List<EngineeringNotification>();

    public void ApplyScores(decimal severity, decimal confidence, decimal impact)
    {
        SeverityScore = Clamp01(severity);
        ConfidenceScore = Clamp01(confidence);
        ImpactScore = Clamp01(impact);
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    public void Approve(string? actor, string? notes)
    {
        Status = EngineeringInsightStatus.Approved;
        ReviewedBy = actor;
        ReviewedAt = DateTimeOffset.UtcNow;
        ReviewNotes = notes;
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    public void Reject(string? actor, string? notes)
    {
        Status = EngineeringInsightStatus.Rejected;
        ReviewedBy = actor;
        ReviewedAt = DateTimeOffset.UtcNow;
        ReviewNotes = notes;
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    private static decimal Clamp01(decimal value) => Math.Clamp(value, 0m, 1m);
}

public sealed class SuggestedBacklogItem : AuditableEntity
{
    public Guid EngineeringInsightId { get; set; }
    public EngineeringInsight? EngineeringInsight { get; set; }
    public required string Title { get; set; }
    public required string Description { get; set; }
    public string AcceptanceCriteria { get; set; } = string.Empty;
    public string Priority { get; set; } = "Medium";
    public SuggestedBacklogItemStatus Status { get; set; } = SuggestedBacklogItemStatus.Suggested;
    public string? ExternalWorkItemId { get; set; }
    public bool CreatedInExternalSystem { get; set; }
    public string? ReviewedBy { get; set; }
    public DateTimeOffset? ReviewedAt { get; set; }
    public string? ReviewNotes { get; set; }

    public void Approve(string? actor, string? notes)
    {
        Status = SuggestedBacklogItemStatus.Approved;
        ReviewedBy = actor;
        ReviewedAt = DateTimeOffset.UtcNow;
        ReviewNotes = notes;
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    public void Reject(string? actor, string? notes)
    {
        Status = SuggestedBacklogItemStatus.Rejected;
        ReviewedBy = actor;
        ReviewedAt = DateTimeOffset.UtcNow;
        ReviewNotes = notes;
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    public void MarkCreatedInAzureDevOps(string workItemId)
    {
        ExternalWorkItemId = workItemId;
        CreatedInExternalSystem = true;
        Status = SuggestedBacklogItemStatus.CreatedInAzureDevOps;
        UpdatedAt = DateTimeOffset.UtcNow;
    }
}

public sealed class EngineeringNotification : AuditableEntity
{
    public Guid EngineeringInsightId { get; set; }
    public EngineeringInsight? EngineeringInsight { get; set; }
    public string Channel { get; set; } = "Admin";
    public string? Recipient { get; set; }
    public required string Message { get; set; }
    public bool IsSent { get; set; }
    public DateTimeOffset? SentAt { get; set; }

    public void MarkSent()
    {
        IsSent = true;
        SentAt = DateTimeOffset.UtcNow;
        UpdatedAt = DateTimeOffset.UtcNow;
    }
}

public sealed class WeeklyEngineeringIntelligenceReport : AuditableEntity
{
    public DateOnly WeekStart { get; set; }
    public required string Title { get; set; }
    public required string ContentMarkdown { get; set; }
    public string? TrendsSummary { get; set; }
    public string? KnowledgeGapsSummary { get; set; }
    public string? TechnicalDebtSummary { get; set; }
    public int? PromptVersion { get; set; }
}
