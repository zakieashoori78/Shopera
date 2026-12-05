using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Shopera.Infrastructure.Persistence.Outbox;

namespace Shopera.Infrastructure.Persistence.Configurations;

public sealed class OutboxMessageConfiguration : IEntityTypeConfiguration<OutboxMessage>
{
    public void Configure(EntityTypeBuilder<OutboxMessage> builder)
    {
        builder.ToTable("OutboxMessages", table =>
        {
            table.HasCheckConstraint("CK_OutboxMessages_RetryCount_NonNegative", "[RetryCount] >= 0");
        });

        builder.HasKey(x => x.Id);
        builder.Property(x => x.EventType).HasMaxLength(500).IsRequired();
        builder.Property(x => x.Payload).HasColumnType("nvarchar(max)").IsRequired();
        builder.Property(x => x.OccurredOnUtc).IsRequired();
        builder.Property(x => x.AvailableOnUtc).IsRequired();
        builder.Property(x => x.RetryCount).IsRequired();
        builder.Property(x => x.LastError).HasMaxLength(4000);

        builder.HasIndex(x => new { x.ProcessedOnUtc, x.DeadLetteredOnUtc, x.AvailableOnUtc, x.LockedUntilUtc })
            .HasDatabaseName("IX_OutboxMessages_Processing");
        builder.HasIndex(x => x.LockId)
            .HasDatabaseName("IX_OutboxMessages_LockId");
    }
}
