    using Microsoft.EntityFrameworkCore;
    using PayLink.Domain.Entities;

    namespace PayLink.Infrastructure.Data;

    public class PayLinkDbContext : DbContext
    {
        public PayLinkDbContext(DbContextOptions<PayLinkDbContext> options)
            : base(options)
        {
        }

        public DbSet<User> Users => Set<User>();
        public DbSet<Wallet> Wallets => Set<Wallet>();
        public DbSet<WalletTopUp> WalletTopUps => Set<WalletTopUp>();
        public DbSet<WalletHold> WalletHolds => Set<WalletHold>();
        public DbSet<LedgerEntry> LedgerEntries => Set<LedgerEntry>();
        public DbSet<Biller> Billers => Set<Biller>();
        public DbSet<BillerService> BillerServices => Set<BillerService>();
        public DbSet<Promotion> Promotions => Set<Promotion>();
        public DbSet<Payment> Payments => Set<Payment>();
        public DbSet<PaymentStateHistory> PaymentStateHistories => Set<PaymentStateHistory>();
        public DbSet<RefundRequest> RefundRequests => Set<RefundRequest>();
        public DbSet<BillerCallback> BillerCallbacks => Set<BillerCallback>();
        public DbSet<Notification> Notifications => Set<Notification>();
        public DbSet<SettlementFile> SettlementFiles => Set<SettlementFile>();
        public DbSet<ReconciliationDiscrepancy> ReconciliationDiscrepancies => Set<ReconciliationDiscrepancy>();
        public DbSet<SystemConfig> SystemConfigs => Set<SystemConfig>();
        public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.ApplyConfigurationsFromAssembly(typeof(PayLinkDbContext).Assembly);
            base.OnModelCreating(modelBuilder);
        }
    }