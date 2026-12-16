using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PayLink.Domain.Entities;

namespace PayLink.Infrastructure.Data.Configurations;

public sealed class BillerServiceConfiguration : IEntityTypeConfiguration<BillerService>
{
    public void Configure(EntityTypeBuilder<BillerService> builder)
    {
        builder.ToTable("biller_services");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id).HasColumnName("id");
        builder.Property(x => x.BillerId).HasColumnName("biller_id").IsRequired();
        builder.Property(x => x.Code).HasColumnName("code").HasMaxLength(50).IsRequired();
        builder.Property(x => x.Name).HasColumnName("name").HasMaxLength(200).IsRequired();
        builder.Property(x => x.RequiredFieldsJson).HasColumnName("required_fields_json").HasColumnType("text").IsRequired();
        builder.Property(x => x.MinAmount).HasColumnName("min_amount").HasPrecision(19, 4).IsRequired();
        builder.Property(x => x.MaxAmount).HasColumnName("max_amount").HasPrecision(19, 4).IsRequired();
        builder.Property(x => x.FeeType).HasColumnName("fee_type").HasConversion<string>().HasMaxLength(30).IsRequired();
        builder.Property(x => x.FeeValue).HasColumnName("fee_value").HasPrecision(19, 4).IsRequired();
        builder.Property(x => x.MinFee).HasColumnName("min_fee").HasPrecision(19, 4);
        builder.Property(x => x.TierThreshold).HasColumnName("tier_threshold").HasPrecision(19, 4);
        builder.Property(x => x.TierFeeAboveThreshold).HasColumnName("tier_fee_above_threshold").HasPrecision(19, 4);
        builder.Property(x => x.IsActive).HasColumnName("is_active").IsRequired();

        builder.HasIndex(x => new { x.BillerId, x.Code }).IsUnique();
    }
}