
using Microsoft.EntityFrameworkCore;
using PayLink.Domain.Payments;

namespace PayLink.Infrastructure.Data;

public class PayLinkDbContext : DbContext
{
    public DbSet<Payment> Payments => Set<Payment>();

    public PayLinkDbContext(
        DbContextOptions<PayLinkDbContext> options)
        : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var payment = modelBuilder.Entity<Payment>();
        payment.HasKey(p => p.Id);
        payment.HasIndex(p => new { p.CustomerId, p.IdempotencyKey }).IsUnique();
        payment.Property(p => p.CustomerId).HasMaxLength(128).IsRequired();
        payment.Property(p => p.IdempotencyKey).HasMaxLength(128).IsRequired();
        payment.Property(p => p.BillerCode).HasMaxLength(64).IsRequired();
        payment.Property(p => p.BillAmount).HasPrecision(19, 4);
        payment.Property(p => p.Fee).HasPrecision(19, 4);
        payment.Property(p => p.Status).HasConversion<string>().HasMaxLength(32).IsRequired();
        payment.Property(p => p.FailureReason).HasMaxLength(512);
        payment.Ignore(p => p.Total);
    }
}
