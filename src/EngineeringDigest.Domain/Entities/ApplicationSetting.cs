using EngineeringDigest.Domain.SeedWork;

namespace EngineeringDigest.Domain.Entities;

public sealed class ApplicationSetting : AuditableEntity
{
    public required string Key { get; set; }
    public required string ValueJson { get; set; }
    public string? Description { get; set; }
}
