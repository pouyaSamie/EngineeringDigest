using EngineeringDigest.Application.EngineeringIntelligence;

namespace EngineeringDigest.Infrastructure.EngineeringIntelligence;

public sealed class EngineeringInsightScoringService : IEngineeringInsightScoringService
{
    private static readonly string[] HighImpactTerms = ["security", "auth", "performance", "scalability", "database", "architecture", "deployment", "observability"];
    private static readonly string[] DebtTerms = ["legacy", "deprecated", "migration", "refactor", "technical debt", "breaking change", "outdated"];

    public EngineeringInsightScores Score(string title, string evidence, string projectTechnologies)
    {
        var text = $"{title} {evidence} {projectTechnologies}";
        var severity = ContainsAny(text, DebtTerms) ? 0.8m : 0.45m;
        var impact = ContainsAny(text, HighImpactTerms) ? 0.85m : 0.55m;
        var confidence = string.IsNullOrWhiteSpace(evidence) ? 0.35m : Math.Min(0.95m, 0.55m + Math.Min(evidence.Length, 2000) / 5000m);
        return new EngineeringInsightScores(severity, confidence, impact);
    }

    private static bool ContainsAny(string text, IEnumerable<string> terms) =>
        terms.Any(term => text.Contains(term, StringComparison.OrdinalIgnoreCase));
}
