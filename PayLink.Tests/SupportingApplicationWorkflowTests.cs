using PayLink.Application.Auditing;
using PayLink.Application.Common.Exceptions;
using PayLink.Application.Notifications;
using PayLink.Application.Reconciliation;
using PayLink.Application.Reconciliation.DTOs;
using PayLink.Domain.Entities;
using PayLink.Domain.Enums;

namespace PayLink.Tests;

public sealed class SupportingApplicationWorkflowTests
{
    [Fact]
    public async Task DispatchNotification_WhenSenderFails_PersistsRetryAndReturnsFailure()
    {
        var notification = new Notification(
            Guid.NewGuid(), null, Guid.NewGuid(), NotificationChannel.Sms,
            "PAYMENT_COMPLETED", "01000000000", "Payment completed.");
        var repository = new NotificationRepositoryFake(notification);
        var handler = new DispatchNotificationHandler(repository, new NotificationSenderFake(
            new InvalidOperationException("provider unavailable")));

        var result = await handler.HandleAsync(new DispatchNotificationCommand(notification.Id));

        Assert.Equal(NotificationStatus.Failed, result.Status);
        Assert.Equal(1, result.RetryCount);
        Assert.Equal("provider unavailable", result.LastError);
        Assert.Same(notification, repository.SavedNotification);
    }

    [Fact]
    public async Task DispatchNotification_WhenNotificationMissing_ThrowsNotFound()
    {
        var handler = new DispatchNotificationHandler(
            new NotificationRepositoryFake(null),
            new NotificationSenderFake());

        await Assert.ThrowsAsync<ApplicationNotFoundException>(() =>
            handler.HandleAsync(new DispatchNotificationCommand(Guid.NewGuid())));
    }

    [Fact]
    public void Notification_MarksUndeliveredAfterInitialAttemptAndThreeRetriesFail()
    {
        var notification = new Notification(
            Guid.NewGuid(), null, Guid.NewGuid(), NotificationChannel.Email,
            "PAYMENT_COMPLETED", "customer@test.com", "Payment completed.");

        notification.MarkFailed("initial delivery failed");
        notification.MarkFailed("retry one failed");
        notification.MarkFailed("retry two failed");
        Assert.Equal(NotificationStatus.Failed, notification.Status);
        notification.MarkFailed("retry three failed");

        Assert.Equal(NotificationStatus.Undelivered, notification.Status);
        Assert.Equal(4, notification.RetryCount);
    }

    [Fact]
    public async Task RecordAuditLog_AppendsImmutableAuditEntry()
    {
        var repository = new AuditLogRepositoryFake();
        var handler = new RecordAuditLogHandler(repository);

        var result = await handler.HandleAsync(new RecordAuditLogCommand(
            Guid.NewGuid(), AuditActorType.Admin, "RefundApproved", "RefundRequest",
            Guid.NewGuid().ToString(), "Support approved the refund."));

        Assert.NotEqual(Guid.Empty, result.Id);
        Assert.NotNull(repository.AuditLog);
        Assert.Equal("RefundApproved", repository.AuditLog.Action);
    }

    [Fact]
    public async Task ReconcileSettlement_ReportsUnmatchedBillerRecord()
    {
        var repository = new ReconciliationRepositoryFake();
        var handler = new ReconcileSettlementHandler(repository);
        var command = new ReconcileSettlementCommand(
            Guid.NewGuid(), new DateOnly(2026, 12, 17), "settlement.csv",
            [new SettlementEntry("BILLER-TX-1", "SUCCESS", 120m)]);

        var report = await handler.HandleAsync(command);

        var discrepancy = Assert.Single(report.Discrepancies);
        Assert.Equal("UnmatchedBillerRecord", discrepancy.Type);
        Assert.Equal("BILLER-TX-1", discrepancy.BillerTransactionReference);
        Assert.NotNull(repository.SavedFile);
        Assert.Equal(SettlementFileStatus.Reconciled, repository.SavedFile.Status);
    }

    [Fact]
    public async Task ReconcileSettlement_RejectsDuplicateReferences()
    {
        var handler = new ReconcileSettlementHandler(new ReconciliationRepositoryFake());
        var reference = "BILLER-TX-1";
        var command = new ReconcileSettlementCommand(
            Guid.NewGuid(), new DateOnly(2026, 12, 17), "settlement.csv",
            [new SettlementEntry(reference, "SUCCESS", 120m),
             new SettlementEntry(reference, "SUCCESS", 120m)]);

        await Assert.ThrowsAsync<ApplicationValidationException>(() => handler.HandleAsync(command));
    }

    [Fact]
    public async Task GetDailyPaymentTotals_ReturnsEmptyRowsWhenThereAreNoPayments()
    {
        var date = new DateOnly(2026, 12, 17);
        var handler = new GetDailyPaymentTotalsHandler(new ReconciliationRepositoryFake());

        var result = await handler.HandleAsync(new GetDailyPaymentTotalsQuery(date));

        Assert.Equal(date, result.Date);
        Assert.Empty(result.Billers);
    }

    private sealed class NotificationRepositoryFake(Notification? notification) : INotificationRepository
    {
        public Notification? SavedNotification { get; private set; }

        public Task<IReadOnlyList<Guid>> GetDispatchableNotificationIdsAsync(
            int batchSize, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<Guid>>(notification is null ? [] : [notification.Id]);

        public Task<Notification?> GetForDispatchAsync(Guid notificationId, CancellationToken cancellationToken = default) =>
            Task.FromResult(notification?.Id == notificationId ? notification : null);

        public Task SaveAsync(Notification item, CancellationToken cancellationToken = default)
        {
            SavedNotification = item;
            return Task.CompletedTask;
        }
        public Task<IReadOnlyList<Notification>> GetByUserIdAsync(
            Guid userId, int skip, int take, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<Notification>>([]);
    }

    private sealed class NotificationSenderFake(Exception? failure = null) : INotificationSender
    {
        public Task SendAsync(Notification notification, CancellationToken cancellationToken = default) =>
            failure is null ? Task.CompletedTask : Task.FromException(failure);
    }

    private sealed class AuditLogRepositoryFake : IAuditLogRepository
    {
        public AuditLog? AuditLog { get; private set; }

        public Task AddAsync(AuditLog auditLog, CancellationToken cancellationToken = default)
        {
            AuditLog = auditLog;
            return Task.CompletedTask;
        }
    }

    private sealed class ReconciliationRepositoryFake : IReconciliationRepository
    {
        public SettlementFile? SavedFile { get; private set; }

        public Task<IReadOnlyList<Payment>> GetPaymentsForSettlementAsync(
            Guid billerId, DateOnly settlementDate, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<Payment>>([]);

        public Task SaveReportAsync(
            SettlementFile settlementFile,
            IReadOnlyCollection<ReconciliationDiscrepancy> discrepancies,
            CancellationToken cancellationToken = default)
        {
            SavedFile = settlementFile;
            return Task.CompletedTask;
        }

        public Task<IReadOnlyList<BillerDailyPaymentTotals>> GetDailyTotalsAsync(
            DateOnly date, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<BillerDailyPaymentTotals>>([]);
        public Task<IReadOnlyList<ReconciliationDiscrepancy>> GetDiscrepanciesAsync(
            DiscrepancyResolutionStatus? status = null,
            CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<ReconciliationDiscrepancy>>([]);
    }
}
