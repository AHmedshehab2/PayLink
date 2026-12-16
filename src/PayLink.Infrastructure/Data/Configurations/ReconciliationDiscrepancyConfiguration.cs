using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PayLink.Domain.Entities;

namespace PayLink.Infrastructure.Data.Configurations;

public sealed class ReconciliationDiscrepancyConfiguration : IEntityTypeConfiguration<ReconciliationDiscrepancy>
{
    public void Configure(EntityTypeBuilder<ReconciliationDiscrepancy> builder)
    {
        builder.ToTable("reconciliation_discrepancies");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id).HasColumnName("id");
        builder.Property(x => x.SettlementFileId).HasColumnName("settlement_file_id").IsRequired();
        builder.Property(x => x.PaymentId).HasColumnName("payment_id");
        builder.Property(x => x.BillerTxRef).HasColumnName("biller_tx_ref").HasMaxLength(128).IsRequired();
        builder.Property(x => x.DiscrepancyType).HasColumnName("discrepancy_type").HasMaxLength(100).IsRequired();
        builder.Property(x => x.PaylinkState).HasColumnName("paylink_state").HasMaxLength(50).IsRequired();
        builder.Property(x => x.BillerStatus).HasColumnName("biller_status").HasMaxLength(50).IsRequired();
        builder.Property(x => x.ResolutionStatus).HasColumnName("resolution_status").HasConversion<string>().HasMaxLength(30).IsRequired();
        builder.Property(x => x.ResolvedBy).HasColumnName("resolved_by");
        builder.Property(x => x.CreatedAt).HasColumnName("created_at").IsRequired();

        builder.HasOne(x => x.Payment)
            .WithMany()
            .HasForeignKey(x => x.PaymentId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Resolver)
            .WithMany()
            .HasForeignKey(x => x.ResolvedBy)
            .OnDelete(DeleteBehavior.Restrict);
    }
}