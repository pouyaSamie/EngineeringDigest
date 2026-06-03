namespace EngineeringDigest.Infrastructure.Settings;

public static class ApplicationSettingKeys
{
    public const string LoggingMinimumLevel = "Logging.MinimumLevel";
    public const string LoggingRetentionDays = "Logging.RetentionDays";
    public const string LoggingCleanupEnabled = "Logging.CleanupEnabled";
    public const string LoggingCleanupIntervalHours = "Logging.CleanupIntervalHours";
    public const string AuthenticationGoogleAllowedDomains = "Authentication.Google.AllowedDomains";
    public const string AuthenticationGoogleAdminEmails = "Authentication.Google.AdminEmails";
    public const string AuthenticationGoogleRoleAssignments = "Authentication.Google.RoleAssignments";
}
