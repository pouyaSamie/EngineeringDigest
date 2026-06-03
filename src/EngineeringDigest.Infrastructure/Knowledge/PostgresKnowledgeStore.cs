using EngineeringDigest.Application.Knowledge;
using EngineeringDigest.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EngineeringDigest.Infrastructure.Knowledge;

public sealed class PostgresKnowledgeStore(KnowledgeDbContext dbContext) : IKnowledgeStore
{
    public Task<bool> CanConnectAsync(CancellationToken cancellationToken) =>
        dbContext.Database.CanConnectAsync(cancellationToken);
}
