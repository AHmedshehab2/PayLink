using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PayLink.Domain.Entities;

namespace PayLink.Infrastructure.Data.Configurations;

public sealed class BillerConfiguration : IEntityTypeConfiguration<Biller>
{
    public void Configure(EntityTypeBuilder<Biller> builder)
    {
        builder.ToTable("billers");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id).HasColumnName("id");
        builder.Property(x => x.Code).HasColumnName("code").HasMaxLength(50).IsRequired();
        builder.Property(x => x.Name).HasColumnName("name").HasMaxLength(200).IsRequired();
        builder.Property(x => x.Category).HasColumnName("category").HasConversion<string>().HasMaxLength(30).IsRequired();
        builder.Property(x => x.AdapterType).HasColumnName("adapter_type").HasMaxLength(100).IsRequired();
        builder.Property(x => x.BaseUrl).HasColumnName("base_url").HasMaxLength(500).IsRequired();
        builder.Property(x => x.IsActive).HasColumnName("is_active").IsRequired();
        builder.Property(x => x.CreatedAt).HasColumnName("created_at").IsRequired();

        builder.HasIndex(x => x.Code).IsUnique();

        builder.HasMany(x => x.Services)
            .WithOne(x => x.Biller)
            .HasForeignKey(x => x.BillerId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.Navigation(x => x.Services).UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.HasMany(x => x.Promotions)
            .WithOne(x => x.Biller)
            .HasForeignKey(x => x.BillerId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.Navigation(x => x.Promotions).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}