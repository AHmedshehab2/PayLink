
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PayLink.Domain.Entities;

namespace PayLink.Infrastructure.Data.Configurations;

public sealed class PaymentsPaymentStateHistoryConfiguration
    : IEntityTypeConfiguration<PaymentStateHistory>
{
    public void Configure(EntityTypeBuilder<PaymentStateHistory> builder)
    {
        builder.ToTable("payment_state_history");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasColumnName("id")
            .ValueGeneratedNever();

        builder.Property(x => x.PaymentId)
            .HasColumnName("payment_id")
            .IsRequired();

        builder.Property(x => x.FromState)
            .HasColumnName("from_state")
            .HasConversion<string>()
            .HasMaxLength(30);

        builder.Property(x => x.ToState)
            .HasColumnName("to_state")
            .HasConversion<string>()
            .HasMaxLength(30)
            .IsRequired();

        builder.Property(x => x.EventName)
            .HasColumnName("event_name")
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(x => x.Reason)
            .HasColumnName("reason")
            .HasMaxLength(500)
            .IsRequired();

        builder.Property(x => x.OccurredAt)
            .HasColumnName("occurred_at")
            .IsRequired();

        builder.HasIndex(x => new { x.PaymentId, x.OccurredAt });

        builder.HasOne(x => x.Payment)
            .WithMany(x => x.StateHistory)
            .HasForeignKey(x => x.PaymentId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
