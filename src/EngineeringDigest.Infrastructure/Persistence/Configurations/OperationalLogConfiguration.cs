using EngineeringDigest.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EngineeringDigest.Infrastructure.Persistence.Configurations;

public sealed class OperationalLogConfiguration : IEntityTypeConfiguration<OperationalLog>
{
    public void Configure(EntityTypeBuilder<OperationalLog> builder)
    {
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Level).HasMaxLength(32).IsRequired();
        builder.Property(x => x.Source).HasMaxLength(300);
        builder.Property(x => x.Message).HasMaxLength(4000).IsRequired();
        builder.Property(x => x.CorrelationId).HasMaxLength(128);
        builder.Property(x => x.TraceId).HasMaxLength(128);
        builder.Property(x => x.Actor).HasMaxLength(256);
        builder.Property(x => x.Exception).HasColumnType("text");
        builder.Property(x => x.DetailsJson).HasColumnType("jsonb");
        builder.HasIndex(x => x.Timestamp);
        builder.HasIndex(x => new { x.Level, x.Timestamp });
        builder.HasIndex(x => new { x.Source, x.Timestamp });
        builder.HasIndex(x => x.CorrelationId);
        builder.HasQueryFilter(x => !x.IsDeleted);
    }
}
