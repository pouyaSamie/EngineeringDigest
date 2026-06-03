using Microsoft.Extensions.Configuration;
using Wolverine;
using Wolverine.EntityFrameworkCore;
using Wolverine.ErrorHandling;
using Wolverine.Postgresql;

namespace EngineeringDigest.Infrastructure.Messaging;

public static class WolverineConfiguration
{
    public static void ConfigureEngineeringDigestWolverine(this WolverineOptions options, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("ConnectionStrings:DefaultConnection is required.");

        options.Discovery.IncludeAssembly(typeof(VideoWorkflowHandlers).Assembly);
        options.Discovery.IncludeType<VideoWorkflowHandlers>();
        options.Discovery.IncludeType<EngineeringIntelligenceHandlers>();
        options.Discovery.IncludeType<OperationalLogHandlers>();
        options.PersistMessagesWithPostgresql(connectionString, "wolverine");
        options.UseEntityFrameworkCoreTransactions();
        options.Policies.UseDurableLocalQueues();
        options.Policies.UseDurableOutboxOnAllSendingEndpoints();
        options.Durability.InboxStaleTime = TimeSpan.FromMinutes(10);
        options.Durability.OutboxStaleTime = TimeSpan.FromMinutes(10);
        options.PublishFaultEvents();
        options.Policies.OnException<HttpRequestException>()
            .RetryWithCooldown(TimeSpan.FromSeconds(2), TimeSpan.FromSeconds(10), TimeSpan.FromSeconds(30), TimeSpan.FromMinutes(2));
        options.Policies.OnException<TaskCanceledException>()
            .RetryWithCooldown(TimeSpan.FromSeconds(2), TimeSpan.FromSeconds(10), TimeSpan.FromSeconds(30), TimeSpan.FromMinutes(2));
        options.Policies.OnException<InvalidOperationException>()
            .RetryWithCooldown(TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(5), TimeSpan.FromSeconds(15));
    }
}
