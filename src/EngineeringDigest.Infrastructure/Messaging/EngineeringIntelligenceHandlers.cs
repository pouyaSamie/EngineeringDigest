using System.Diagnostics;
using EngineeringDigest.Application.EngineeringIntelligence;
using EngineeringDigest.Application.Messaging;
using EngineeringDigest.Domain.Entities;
using EngineeringDigest.Domain.Enums;
using EngineeringDigest.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace EngineeringDigest.Infrastructure.Messaging;

public sealed class EngineeringIntelligenceHandlers(
    EngineeringDigestDbContext dbContext,
    IEngineeringIntelligenceService engineeringIntelligenceService,
    ILogger<EngineeringIntelligenceHandlers> logger)
{
    public async Task Handle(AnalyzeProjectImpact command, CancellationToken cancellationToken)
    {
        var job = await StartJobAsync(nameof(AnalyzeProjectImpact), cancellationToken);
        try
        {
            await engineeringIntelligenceService.AnalyzeProjectImpactAsync(command.ProjectContextId, command.KnowledgeArticleId, cancellationToken);
            job.Complete();
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            await FailJobAsync(job, ex, cancellationToken);
            throw;
        }
    }

    public async Task Handle(DetectTechnologyTrends command, CancellationToken cancellationToken)
    {
        var job = await StartJobAsync(nameof(DetectTechnologyTrends), cancellationToken);
        try
        {
            await engineeringIntelligenceService.DetectTechnologyTrendsAsync(cancellationToken);
            job.Complete();
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            await FailJobAsync(job, ex, cancellationToken);
            throw;
        }
    }

    public async Task Handle(DetectKnowledgeGaps command, CancellationToken cancellationToken)
    {
        var job = await StartJobAsync(nameof(DetectKnowledgeGaps), cancellationToken);
        try
        {
            await engineeringIntelligenceService.DetectKnowledgeGapsAsync(cancellationToken);
            job.Complete();
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            await FailJobAsync(job, ex, cancellationToken);
            throw;
        }
    }

    public async Task Handle(DetectTechnicalDebtSignals command, CancellationToken cancellationToken)
    {
        var job = await StartJobAsync(nameof(DetectTechnicalDebtSignals), cancellationToken);
        try
        {
            await engineeringIntelligenceService.DetectTechnicalDebtSignalsAsync(cancellationToken);
            job.Complete();
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            await FailJobAsync(job, ex, cancellationToken);
            throw;
        }
    }

    public async Task Handle(GenerateWeeklyEngineeringIntelligenceReport command, CancellationToken cancellationToken)
    {
        var job = await StartJobAsync(nameof(GenerateWeeklyEngineeringIntelligenceReport), cancellationToken);
        try
        {
            await engineeringIntelligenceService.GenerateWeeklyReportAsync(command.WeekStart, cancellationToken);
            job.Complete();
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            await FailJobAsync(job, ex, cancellationToken);
            throw;
        }
    }

    public async Task Handle(ReviewEngineeringInsight command, CancellationToken cancellationToken)
    {
        await engineeringIntelligenceService.ReviewInsightAsync(command.InsightId, command.Approved, command.Actor, command.Notes, cancellationToken);
        AddAudit("EngineeringInsight", command.InsightId, command.Approved ? "Approved" : "Rejected", command.Actor, command.Notes);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task Handle(ReviewSuggestedBacklogItem command, CancellationToken cancellationToken)
    {
        await engineeringIntelligenceService.ReviewBacklogItemAsync(command.BacklogItemId, command.Approved, command.Actor, command.Notes, cancellationToken);
        AddAudit("SuggestedBacklogItem", command.BacklogItemId, command.Approved ? "Approved" : "Rejected", command.Actor, command.Notes);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task Handle(CreateApprovedBacklogItemInAzureDevOps command, CancellationToken cancellationToken)
    {
        var workItemId = await engineeringIntelligenceService.CreateAzureDevOpsWorkItemAsync(command.BacklogItemId, cancellationToken);
        AddAudit("SuggestedBacklogItem", command.BacklogItemId, "AzureDevOpsCreateRequested", command.Actor, workItemId is null ? "Creation disabled or item not approved." : $"WorkItemId={workItemId}");
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private async Task<ProcessingJob> StartJobAsync(string jobType, CancellationToken cancellationToken)
    {
        var job = new ProcessingJob
        {
            JobType = jobType,
            CorrelationId = Activity.Current?.TraceId.ToString()
        };
        dbContext.ProcessingJobs.Add(job);
        await dbContext.SaveChangesAsync(cancellationToken);
        return job;
    }

    private async Task FailJobAsync(ProcessingJob job, Exception exception, CancellationToken cancellationToken)
    {
        logger.LogError(exception, "Engineering intelligence job {JobId} {JobType} failed.", job.Id, job.JobType);
        job.Fail(exception.Message);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private void AddAudit(string entityName, Guid entityId, string action, string? actor, string? details)
    {
        dbContext.AuditTrails.Add(new AuditTrail
        {
            EntityName = entityName,
            EntityId = entityId,
            Action = action,
            Actor = actor,
            Details = details
        });
    }
}
