using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PayLink.Domain.Entities;

namespace PayLink.Infrastructure.Data.Configurations;

public sealed class PaymentConfiguration : IEntityTypeConfiguration<Payment>
{
    public void Configure(EntityTypeBuilder<Payment> builder)
    {
        builder.ToTable("payments");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id).HasColumnName("id");
        builder.Property(x => x.Reference).HasColumnName("reference").HasMaxLength(64).IsRequired();
        builder.Property(x => x.IdempotencyKey).HasColumnName("idempotency_key").HasMaxLength(128).IsRequired();
        builder.Property(x => x.CustomerWalletId).HasColumnName("customer_wallet_id").IsRequired();
        builder.Property(x => x.AgentId).HasColumnName("agent_id");
        builder.Property(x => x.BillerServiceId).HasColumnName("biller_service_id").IsRequired();
        builder.Property(x => x.AccountIdentifier).HasColumnName("account_identifier").HasMaxLength(128).IsRequired();
        builder.Property(x => x.BillAmount).HasColumnName("bill_amount").HasPrecision(19, 4).IsRequired();
        builder.Property(x => x.ServiceFee).HasColumnName("service_fee").HasPrecision(19, 4).IsRequired();
        builder.Property(x => x.TotalAmount).HasColumnName("total_amount").HasPrecision(19, 4).IsRequired();
        builder.Property(x => x.AgentCommission).HasColumnName("agent_commission").HasPrecision(19, 4).IsRequired();
        builder.Property(x => x.Status).HasColumnName("state").HasConversion<string>().HasMaxLength(30).IsRequired();
        builder.Property(x => x.FailureReason).HasColumnName("failure_reason").HasMaxLength(500);
        builder.Property(x => x.BillerTxRef).HasColumnName("biller_tx_ref").HasMaxLength(128);
        builder.Property(x => x.RetryCount).HasColumnName("retry_count").IsRequired();
        builder.Property(x => x.NextRetryAt).HasColumnName("next_retry_at");
        builder.Property(x => x.CreatedAt).HasColumnName("created_at").IsRequired();
        builder.Property(x => x.UpdatedAt).HasColumnName("updated_at").IsRequired();

        builder.HasIndex(x => x.Reference).IsUnique();
        builder.HasIndex(x => x.IdempotencyKey).IsUnique();

        builder.HasOne(x => x.CustomerWallet)
            .WithMany()
            .HasForeignKey(x => x.CustomerWalletId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Agent)
            .WithMany()
            .HasForeignKey(x => x.AgentId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.BillerService)
            .WithMany()
            .HasForeignKey(x => x.BillerServiceId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(x => x.StateHistory)
            .WithOne(x => x.Payment)
            .HasForeignKey(x => x.PaymentId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(x => x.StateHistory).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}