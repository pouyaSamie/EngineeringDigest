using EngineeringDigest.Application.EngineeringIntelligence;

namespace EngineeringDigest.Infrastructure.EngineeringIntelligence;

public sealed class FakeAzureDevOpsClient : IAzureDevOpsClient
{
    public Task<AzureDevOpsWorkItemResult> CreateWorkItemAsync(AzureDevOpsWorkItemRequest request, CancellationToken cancellationToken)
    {
        var id = $"FAKE-{Guid.CreateVersion7():N}";
        return Task.FromResult(new AzureDevOpsWorkItemResult(id, IsFake: true));
    }
}
