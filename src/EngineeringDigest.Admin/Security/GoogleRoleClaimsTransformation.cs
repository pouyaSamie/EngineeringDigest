using System.Security.Claims;
using EngineeringDigest.Application.Abstractions;
using EngineeringDigest.Infrastructure.Settings;
using Microsoft.AspNetCore.Authentication;

namespace EngineeringDigest.Admin.Security;

public sealed class GoogleRoleClaimsTransformation(
    IApplicationSettingsService settings,
    IConfiguration configuration,
    IHostEnvironment environment) : IClaimsTransformation
{
    public async Task<ClaimsPrincipal> TransformAsync(ClaimsPrincipal principal)
    {
        if (principal.Identity is not ClaimsIdentity identity || !identity.IsAuthenticated)
        {
            return principal;
        }

        if (identity.HasClaim(claim => claim.Type == ClaimTypes.Role))
        {
            return principal;
        }

        var email = principal.FindFirstValue(ClaimTypes.Email) ?? principal.FindFirstValue("email");
        if (string.IsNullOrWhiteSpace(email))
        {
            return principal;
        }

        var normalizedEmail = email.Trim().ToLowerInvariant();
        var allowedDomains = Merge(
            await settings.GetAsync(ApplicationSettingKeys.AuthenticationGoogleAllowedDomains, Array.Empty<string>()),
            ReadConfiguredList("Authentication:Google:AllowedDomains"));
        var adminEmails = Merge(
            await settings.GetAsync(ApplicationSettingKeys.AuthenticationGoogleAdminEmails, Array.Empty<string>()),
            ReadConfiguredList("Authentication:Google:AdminEmails"));
        var roleAssignments = MergeAssignments(
            await settings.GetAsync(ApplicationSettingKeys.AuthenticationGoogleRoleAssignments, new Dictionary<string, string[]>()),
            ParseConfiguredAssignments("Authentication:Google:RoleAssignments"));

        var domain = normalizedEmail.Split('@').LastOrDefault() ?? string.Empty;
        var assignedRoles = FindAssignedRoles(roleAssignments, normalizedEmail);
        var isAdmin = adminEmails.Any(value => value.Equals(normalizedEmail, StringComparison.OrdinalIgnoreCase));
        var isDomainAllowed = allowedDomains.Any(value => value.Equals(domain, StringComparison.OrdinalIgnoreCase));
        var isExplicitlyAllowed = isAdmin || assignedRoles.Length > 0;
        var allowOpenDevelopmentFallback = environment.IsDevelopment() && allowedDomains.Length == 0 && adminEmails.Length == 0 && roleAssignments.Count == 0;

        if (!isExplicitlyAllowed && !isDomainAllowed && !allowOpenDevelopmentFallback)
        {
            return principal;
        }

        var roles = assignedRoles.Length > 0
            ? assignedRoles
            : isAdmin
                ? ["Reader", "Reviewer", "Publisher", "Administrator"]
                : ["Reader"];

        foreach (var role in roles.Distinct(StringComparer.OrdinalIgnoreCase))
        {
            identity.AddClaim(new Claim(ClaimTypes.Role, role));
        }

        return principal;
    }

    private static string[] FindAssignedRoles(Dictionary<string, string[]> assignments, string normalizedEmail)
    {
        foreach (var assignment in assignments)
        {
            if (assignment.Key.Equals(normalizedEmail, StringComparison.OrdinalIgnoreCase))
            {
                return assignment.Value;
            }
        }

        return [];
    }

    private string[] ReadConfiguredList(string key)
    {
        var values = configuration.GetSection(key).Get<string[]>();
        if (values is { Length: > 0 })
        {
            return values;
        }

        var raw = configuration[key];
        return SplitList(raw);
    }

    private Dictionary<string, string[]> ParseConfiguredAssignments(string key)
    {
        var result = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);
        foreach (var entry in ReadConfiguredList(key))
        {
            var parts = entry.Split('=', 2, StringSplitOptions.TrimEntries);
            if (parts.Length != 2 || string.IsNullOrWhiteSpace(parts[0]))
            {
                continue;
            }

            var roles = SplitList(parts[1])
                .Select(NormalizeRole)
                .Where(role => role is not null)
                .Select(role => role!)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToArray();

            if (roles.Length > 0)
            {
                result[parts[0].Trim().ToLowerInvariant()] = roles;
            }
        }

        return result;
    }

    private static string[] SplitList(string? value) =>
        (value ?? string.Empty)
            .Split([',', ';', '\n', '\r'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(item => !string.IsNullOrWhiteSpace(item))
            .Select(item => item.Trim().ToLowerInvariant())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

    private static string[] Merge(string[] databaseValues, string[] configuredValues) =>
        databaseValues
            .Concat(configuredValues)
            .Where(value => !string.IsNullOrWhiteSpace(value))
            .Select(value => value.Trim().ToLowerInvariant())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

    private static Dictionary<string, string[]> MergeAssignments(Dictionary<string, string[]> databaseValues, Dictionary<string, string[]> configuredValues)
    {
        var result = new Dictionary<string, string[]>(databaseValues, StringComparer.OrdinalIgnoreCase);
        foreach (var assignment in configuredValues)
        {
            if (!result.ContainsKey(assignment.Key))
            {
                result[assignment.Key] = assignment.Value;
            }
        }

        return result;
    }

    private static string? NormalizeRole(string role) =>
        role.Equals("Reader", StringComparison.OrdinalIgnoreCase) ? "Reader" :
        role.Equals("Reviewer", StringComparison.OrdinalIgnoreCase) ? "Reviewer" :
        role.Equals("Publisher", StringComparison.OrdinalIgnoreCase) ? "Publisher" :
        role.Equals("Administrator", StringComparison.OrdinalIgnoreCase) ? "Administrator" :
        null;
}
