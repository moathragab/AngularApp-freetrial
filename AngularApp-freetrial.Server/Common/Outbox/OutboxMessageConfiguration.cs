using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AngularApp_freetrial.Server.Common.Outbox;

public sealed class OutboxMessageConfiguration : IEntityTypeConfiguration<OutboxMessage>
{
    public void Configure(EntityTypeBuilder<OutboxMessage> builder)
    {
        builder.ToTable("outbox_messages", "common");

        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();

        builder.Property(x => x.Type)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(x => x.Payload)
            .IsRequired()
            .HasColumnType("jsonb");

        builder.Property(x => x.OccurredAtUtc).IsRequired();
        builder.Property(x => x.ProcessedAtUtc);
        builder.Property(x => x.RetryCount).IsRequired();
        builder.Property(x => x.Error).HasMaxLength(1000);

        // Partial index: only unprocessed rows are indexed for fast worker polling
        builder.HasIndex(x => x.OccurredAtUtc)
            .HasFilter("\"ProcessedAtUtc\" IS NULL")
            .HasDatabaseName("ix_outbox_messages_unprocessed");
    }
}
