using EngineeringDigest.Domain.SeedWork;

namespace EngineeringDigest.Domain.Entities;

public sealed class OperationalLog : AuditableEntity
{
    public DateTimeOffset Timestamp { get; set; } = DateTimeOffset.UtcNow;
    public required string Level { get; set; }
    public string? Source { get; set; }
    public required string Message { get; set; }
    public string? CorrelationId { get; set; }
    public string? TraceId { get; set; }
    public string? Actor { get; set; }
    public Guid? VideoId { get; set; }
    public Guid? ArticleId { get; set; }
    public Guid? JobId { get; set; }
    public string? Exception { get; set; }
    public string? DetailsJson { get; set; }
}
