# Engineering Intelligence

Phase 4 turns approved knowledge into reviewed engineering planning signals.

## Implemented modules

- `ProjectContext`: local model of a project, its technologies, repository URL, and business criticality.
- `EngineeringInsight`: reviewed signal for project impact, technology trends, knowledge gaps, or technical debt.
- `SuggestedBacklogItem`: internal backlog suggestion created from an insight and requiring manual approval.
- `EngineeringNotification`: database-queued admin notification with no external send by default.
- `WeeklyEngineeringIntelligenceReport`: weekly markdown report across generated insights.

## Workflow

1. Knowledge articles are promoted from approved content.
2. Wolverine commands generate insights:
   - `AnalyzeProjectImpact`
   - `DetectTechnologyTrends`
   - `DetectKnowledgeGaps`
   - `DetectTechnicalDebtSignals`
   - `GenerateWeeklyEngineeringIntelligenceReport`
3. Reviewers approve or reject insights and backlog suggestions in `/engineering-intelligence/review`.
4. Azure DevOps work item creation is manual and disabled by default.

## Safety

`IAzureDevOpsClient` is registered as `FakeAzureDevOpsClient`. `AzureDevOps:EnableWorkItemCreation` defaults to `false`, so no work item is created automatically or accidentally. The fake client returns local `FAKE-*` IDs only when explicit export is enabled and triggered.

## Prompt and scoring

Phase 4 prompt templates are database-backed and versioned through `PromptTemplateKind` values for project impact, trend detection, knowledge gaps, technical debt signals, backlog suggestions, and weekly reports. The scoring service is deterministic and clamps severity, confidence, and impact to `0..1`.
