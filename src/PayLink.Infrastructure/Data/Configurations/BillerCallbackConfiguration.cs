using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PayLink.Domain.Entities;

namespace PayLink.Infrastructure.Data.Configurations;

public sealed class BillerCallbackConfiguration : IEntityTypeConfiguration<BillerCallback>
{
    public void Configure(EntityTypeBuilder<BillerCallback> builder)
    {
        builder.ToTable("biller_callbacks");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id).HasColumnName("id");
        builder.Property(x => x.PaymentId).HasColumnName("payment_id");
        builder.Property(x => x.BillerCode).HasColumnName("biller_code").HasMaxLength(50).IsRequired();
        builder.Property(x => x.ExternalTxRef).HasColumnName("external_tx_ref").HasMaxLength(128).IsRequired();
        builder.Property(x => x.IdempotencyToken).HasColumnName("idempotency_token").HasMaxLength(128).IsRequired();
        builder.Property(x => x.PayloadJson).HasColumnName("payload_json").HasColumnType("text").IsRequired();
        builder.Property(x => x.Status).HasColumnName("status").HasConversion<string>().HasMaxLength(30).IsRequired();
        builder.Property(x => x.ReceivedAt).HasColumnName("received_at").IsRequired();

        builder.HasIndex(x => x.IdempotencyToken).IsUnique();

        builder.HasOne(x => x.Payment)
            .WithMany()
            .HasForeignKey(x => x.PaymentId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}