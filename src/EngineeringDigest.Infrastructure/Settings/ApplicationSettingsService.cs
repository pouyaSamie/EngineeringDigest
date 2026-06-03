using System.Text.Json;
using EngineeringDigest.Application.Abstractions;
using EngineeringDigest.Domain.Entities;
using EngineeringDigest.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EngineeringDigest.Infrastructure.Settings;

public sealed class ApplicationSettingsService(EngineeringDigestDbContext dbContext) : IApplicationSettingsService
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public async Task<T> GetAsync<T>(string key, T defaultValue, CancellationToken cancellationToken = default)
    {
        var setting = await dbContext.ApplicationSettings.AsNoTracking()
            .FirstOrDefaultAsync(x => x.Key == key, cancellationToken);

        if (setting is null || string.IsNullOrWhiteSpace(setting.ValueJson))
        {
            return defaultValue;
        }

        try
        {
            return JsonSerializer.Deserialize<T>(setting.ValueJson, JsonOptions) ?? defaultValue;
        }
        catch (JsonException)
        {
            return defaultValue;
        }
    }

    public async Task SetAsync<T>(string key, T value, string? description = null, CancellationToken cancellationToken = default)
    {
        var valueJson = JsonSerializer.Serialize(value, JsonOptions);
        var setting = await dbContext.ApplicationSettings.FirstOrDefaultAsync(x => x.Key == key, cancellationToken);
        if (setting is null)
        {
            dbContext.ApplicationSettings.Add(new ApplicationSetting
            {
                Key = key,
                ValueJson = valueJson,
                Description = description
            });
        }
        else
        {
            setting.ValueJson = valueJson;
            if (description is not null)
            {
                setting.Description = description;
            }
        }

        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
