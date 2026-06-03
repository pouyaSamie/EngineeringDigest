using EngineeringDigest.Domain.EngineeringInsights;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EngineeringDigest.Infrastructure.Persistence.Configurations;

public sealed class ProjectContextConfiguration : IEntityTypeConfiguration<ProjectContext>
{
    public void Configure(EntityTypeBuilder<ProjectContext> builder)
    {
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Name).HasMaxLength(200).IsRequired();
        builder.Property(x => x.Description).HasMaxLength(1000);
        builder.Property(x => x.RepositoryUrl).HasMaxLength(1000);
        builder.Property(x => x.Technologies).HasMaxLength(1000);
        builder.Property(x => x.BusinessCriticality).HasMaxLength(64);
        builder.HasIndex(x => x.Name).IsUnique();
        builder.HasQueryFilter(x => !x.IsDeleted);
    }
}

public sealed class EngineeringInsightConfiguration : IEntityTypeConfiguration<EngineeringInsight>
{
    public void Configure(EntityTypeBuilder<EngineeringInsight> builder)
    {
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Type).HasConversion<string>().HasMaxLength(64);
        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(64);
        builder.Property(x => x.Title).HasMaxLength(500).IsRequired();
        builder.Property(x => x.Summary).HasMaxLength(2000).IsRequired();
        builder.Property(x => x.Evidence).HasColumnType("text").IsRequired();
        builder.Property(x => x.Recommendation).HasMaxLength(2000).IsRequired();
        builder.Property(x => x.SeverityScore).HasPrecision(5, 4);
        builder.Property(x => x.ConfidenceScore).HasPrecision(5, 4);
        builder.Property(x => x.ImpactScore).HasPrecision(5, 4);
        builder.Property(x => x.ReviewedBy).HasMaxLength(256);
        builder.Property(x => x.ReviewNotes).HasMaxLength(2000);
        builder.HasIndex(x => new { x.ProjectContextId, x.KnowledgeArticleId, x.Type, x.Title }).IsUnique();
        builder.HasQueryFilter(x => !x.IsDeleted);
        builder.HasOne(x => x.ProjectContext).WithMany(x => x.Insights).HasForeignKey(x => x.ProjectContextId);
    }
}

public sealed class SuggestedBacklogItemConfiguration : IEntityTypeConfiguration<SuggestedBacklogItem>
{
    public void Configure(EntityTypeBuilder<SuggestedBacklogItem> builder)
    {
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Title).HasMaxLength(500).IsRequired();
        builder.Property(x => x.Description).HasColumnType("text").IsRequired();
        builder.Property(x => x.AcceptanceCriteria).HasColumnType("text");
        builder.Property(x => x.Priority).HasMaxLength(64);
        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(64);
        builder.Property(x => x.ExternalWorkItemId).HasMaxLength(128);
        builder.Property(x => x.ReviewedBy).HasMaxLength(256);
        builder.Property(x => x.ReviewNotes).HasMaxLength(2000);
        builder.HasIndex(x => x.EngineeringInsightId);
        builder.HasQueryFilter(x => !x.IsDeleted);
        builder.HasOne(x => x.EngineeringInsight).WithMany(x => x.SuggestedBacklogItems).HasForeignKey(x => x.EngineeringInsightId);
    }
}

public sealed class EngineeringNotificationConfiguration : IEntityTypeConfiguration<EngineeringNotification>
{
    public void Configure(EntityTypeBuilder<EngineeringNotification> builder)
    {
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Channel).HasMaxLength(64);
        builder.Property(x => x.Recipient).HasMaxLength(256);
        builder.Property(x => x.Message).HasMaxLength(1000).IsRequired();
        builder.HasIndex(x => new { x.EngineeringInsightId, x.Message });
        builder.HasQueryFilter(x => !x.IsDeleted);
        builder.HasOne(x => x.EngineeringInsight).WithMany(x => x.Notifications).HasForeignKey(x => x.EngineeringInsightId);
    }
}

public sealed class WeeklyEngineeringIntelligenceReportConfiguration : IEntityTypeConfiguration<WeeklyEngineeringIntelligenceReport>
{
    public void Configure(EntityTypeBuilder<WeeklyEngineeringIntelligenceReport> builder)
    {
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Title).HasMaxLength(500).IsRequired();
        builder.Property(x => x.ContentMarkdown).HasColumnType("text").IsRequired();
        builder.Property(x => x.TrendsSummary).HasMaxLength(2000);
        builder.Property(x => x.KnowledgeGapsSummary).HasMaxLength(2000);
        builder.Property(x => x.TechnicalDebtSummary).HasMaxLength(2000);
        builder.HasIndex(x => x.WeekStart).IsUnique();
        builder.HasQueryFilter(x => !x.IsDeleted);
    }
}
