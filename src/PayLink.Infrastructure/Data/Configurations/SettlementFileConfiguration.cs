using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PayLink.Domain.Entities;

namespace PayLink.Infrastructure.Data.Configurations;

public sealed class SettlementFileConfiguration : IEntityTypeConfiguration<SettlementFile>
{
    public void Configure(EntityTypeBuilder<SettlementFile> builder)
    {
        builder.ToTable("settlement_files");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id).HasColumnName("id");
        builder.Property(x => x.BillerId).HasColumnName("biller_id").IsRequired();
        builder.Property(x => x.SettlementDate).HasColumnName("settlement_date").HasConversion(
            d => d.ToDateTime(TimeOnly.MinValue),
            d => DateOnly.FromDateTime(d)).HasColumnType("date").IsRequired();
        builder.Property(x => x.FileName).HasColumnName("file_name").HasMaxLength(255).IsRequired();
        builder.Property(x => x.TotalRecords).HasColumnName("total_records").IsRequired();
        builder.Property(x => x.Status).HasColumnName("status").HasConversion<string>().HasMaxLength(30).IsRequired();
        builder.Property(x => x.ImportedAt).HasColumnName("imported_at").IsRequired();

        builder.HasOne(x => x.Biller)
            .WithMany()
            .HasForeignKey(x => x.BillerId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(x => x.Discrepancies)
            .WithOne(x => x.SettlementFile)
            .HasForeignKey(x => x.SettlementFileId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.Navigation(x => x.Discrepancies).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
