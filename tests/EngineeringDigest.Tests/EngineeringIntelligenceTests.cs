using EngineeringDigest.Application.EngineeringIntelligence;
using EngineeringDigest.Domain.EngineeringInsights;
using EngineeringDigest.Domain.Enums;
using EngineeringDigest.Infrastructure.EngineeringIntelligence;
using EngineeringDigest.Infrastructure.Telegram;
using Microsoft.Extensions.Options;
using Xunit;

namespace EngineeringDigest.Tests;

public sealed class EngineeringIntelligenceTests
{
    [Fact]
    public void Azure_devops_creation_is_disabled_by_default()
    {
        var options = new AzureDevOpsOptions();

        Assert.Equal("Fake", options.Mode);
        Assert.False(options.EnableWorkItemCreation);
    }

    [Fact]
    public async Task Fake_azure_devops_client_returns_local_fake_work_item_id()
    {
        var client = new FakeAzureDevOpsClient();

        var result = await client.CreateWorkItemAsync(
            new AzureDevOpsWorkItemRequest("Review auth migration", "Description", "Criteria", "High"),
            CancellationToken.None);

        Assert.True(result.IsFake);
        Assert.StartsWith("FAKE-", result.WorkItemId, StringComparison.Ordinal);
    }

    [Fact]
    public void Engineering_insight_review_is_manual_and_auditable()
    {
        var insight = new EngineeringInsight
        {
            ProjectContextId = Guid.CreateVersion7(),
            Type = EngineeringInsightType.ProjectImpact,
            Title = "Project impact: EF Core migrations",
            Summary = "Review migration strategy.",
            Evidence = "Article evidence",
            Recommendation = "Run an implementation spike."
        };

        insight.ApplyScores(2m, -1m, 0.8m);
        insight.Approve("architect@example.com", "Relevant to current roadmap.");

        Assert.Equal(EngineeringInsightStatus.Approved, insight.Status);
        Assert.Equal(1m, insight.SeverityScore);
        Assert.Equal(0m, insight.ConfidenceScore);
        Assert.Equal("architect@example.com", insight.ReviewedBy);
        Assert.NotNull(insight.ReviewedAt);
    }

    [Fact]
    public void Telegram_split_keeps_long_messages_within_telegram_limit()
    {
        var publisher = new TelegramPublisher(new HttpClient(), Options.Create(new TelegramOptions()));
        var chunks = publisher.SplitForTelegram("عنوان", string.Join("\n\n", Enumerable.Repeat("متن آموزشی درباره ASP.NET Core و EF Core.", 400)));

        Assert.True(chunks.Count > 1);
        Assert.All(chunks, chunk => Assert.True(chunk.Length <= 4096));
    }
}
