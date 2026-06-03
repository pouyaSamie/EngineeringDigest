using EngineeringDigest.Application.EngineeringIntelligence;
using EngineeringDigest.Domain.EngineeringInsights;
using EngineeringDigest.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EngineeringDigest.Infrastructure.EngineeringIntelligence;

public sealed class EngineeringNotificationService(EngineeringDigestDbContext dbContext) : IEngineeringNotificationService
{
    public async Task QueueInsightNotificationAsync(Guid insightId, string message, CancellationToken cancellationToken)
    {
        var exists = await dbContext.EngineeringNotifications.AnyAsync(
            x => x.EngineeringInsightId == insightId && x.Message == message,
            cancellationToken);
        if (exists)
        {
            return;
        }

        dbContext.EngineeringNotifications.Add(new EngineeringNotification
        {
            EngineeringInsightId = insightId,
            Channel = "Admin",
            Message = message,
            IsSent = false
        });
    }
}
