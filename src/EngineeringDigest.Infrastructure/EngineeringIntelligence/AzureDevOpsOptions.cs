namespace EngineeringDigest.Infrastructure.EngineeringIntelligence;

public sealed class AzureDevOpsOptions
{
    public string Mode { get; set; } = "Fake";
    public bool EnableWorkItemCreation { get; set; }
    public string OrganizationUrl { get; set; } = string.Empty;
    public string Project { get; set; } = string.Empty;
    public string PersonalAccessToken { get; set; } = string.Empty;
}
