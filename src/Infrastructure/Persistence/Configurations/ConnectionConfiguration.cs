using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations;

public class ConnectionConfiguration : IEntityTypeConfiguration<Connection>
{
    public void Configure(EntityTypeBuilder<Connection> builder)
    {
        builder.ToTable("connections");

        builder.HasKey(c => c.Id);

        builder.Property(c => c.Id)
            .HasColumnName("id")
            .ValueGeneratedNever();

        builder.Property(c => c.UserId)
            .HasColumnName("user_id")
            .IsRequired();

        builder.HasIndex(c => c.UserId);

        builder.Property(c => c.FinancialInstitutionId)
            .HasColumnName("financial_institution_id")
            .IsRequired(false)
            .IsConcurrencyToken();

        builder.Property(c => c.ProviderId)
            .HasColumnName("provider_id")
            .IsRequired(false)
            .IsConcurrencyToken();

        builder.Property(c => c.InstitutionName)
            .HasColumnName("institution_name")
            .IsRequired(false)
            .IsConcurrencyToken();

        builder.Property(c => c.ExternalConnectionId)
            .HasColumnName("external_connection_id")
            .IsRequired(false)
            .IsConcurrencyToken();

        builder.Property(c => c.Status)
            .HasColumnName("status")
            .HasConversion<string>()
            .HasMaxLength(50)
            .IsRequired()
            .IsConcurrencyToken();

        builder.Property(c => c.CreatedAt)
            .HasColumnName("created_at")
            .IsRequired();

        builder.Property(c => c.UpdatedAt)
            .HasColumnName("updated_at")
            .IsRequired();
    }
}
