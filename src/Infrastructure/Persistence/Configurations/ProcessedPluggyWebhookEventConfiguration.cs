using Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations;

public sealed class ProcessedPluggyWebhookEventConfiguration : IEntityTypeConfiguration<ProcessedPluggyWebhookEvent>
{
    public void Configure(EntityTypeBuilder<ProcessedPluggyWebhookEvent> builder)
    {
        builder.ToTable("processed_pluggy_webhook_events");
        builder.HasKey(e => e.EventId);
        builder.Property(e => e.EventId)
            .HasColumnName("event_id")
            .HasColumnType("text");
        builder.Property(e => e.ProcessedAt)
            .HasColumnName("processed_at")
            .IsRequired();
    }
}
