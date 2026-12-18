using PayLink.Application.Common.Exceptions;
using PayLink.Application.Reconciliation.DTOs;
using PayLink.Domain.Entities;
using PayLink.Domain.Enums;

namespace PayLink.Application.Reconciliation;

public sealed class ReconcileSettlementHandler : IReconcileSettlementHandler
{
    private static readonly HashSet<string> SuccessfulStatuses = new(StringComparer.OrdinalIgnoreCase)
        { "SUCCESS", "COMPLETED", "PAID", "SETTLED" };
    private static readonly HashSet<string> FailedStatuses = new(StringComparer.OrdinalIgnoreCase)
        { "FAILED", "REFUSED", "REJECTED" };
    private static readonly HashSet<string> PendingStatuses = new(StringComparer.OrdinalIgnoreCase)
        { "PENDING", "UNKNOWN", "PROCESSING" };

    private readonly IReconciliationRepository _repository;

    public ReconcileSettlementHandler(IReconciliationRepository repository)
    {
        _repository = repository;
    }

    public async Task<ReconciliationReportDto> HandleAsync(
        ReconcileSettlementCommand command,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);
        Validate(command);

        var file = new SettlementFile(
            Guid.NewGuid(), command.BillerId, command.SettlementDate,
            command.FileName.Trim(), command.Entries.Count);
        var payments = await _repository.GetPaymentsForSettlementAsync(
            command.BillerId, command.SettlementDate, cancellationToken);
        var paymentsByReference = payments
            .Where(payment => !string.IsNullOrWhiteSpace(payment.BillerTxRef))
            .GroupBy(payment => payment.BillerTxRef!, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(group => group.Key, group => group.First(), StringComparer.OrdinalIgnoreCase);
        var seenReferences = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var discrepancies = new List<ReconciliationDiscrepancy>();

        foreach (var entry in command.Entries)
        {
            var reference = entry.BillerTransactionReference.Trim();
            seenReferences.Add(reference);
            if (!paymentsByReference.TryGetValue(reference, out var payment))
            {
                discrepancies.Add(CreateDiscrepancy(
                    file, null, reference, "UnmatchedBillerRecord", "NotFound", entry.Status));
                continue;
            }

            if (!StatusMatches(payment.Status, entry.Status))
            {
                discrepancies.Add(CreateDiscrepancy(
                    file, payment, reference, "StatusMismatch", payment.Status.ToString(), entry.Status));
            }

            if (payment.BillAmount != entry.BillAmount)
            {
                discrepancies.Add(CreateDiscrepancy(
                    file, payment, reference, "AmountMismatch",
                    $"{payment.BillAmount:0.00}", $"{entry.BillAmount:0.00}"));
            }
        }

        foreach (var payment in payments.Where(payment =>
            !string.IsNullOrWhiteSpace(payment.BillerTxRef)
            && !seenReferences.Contains(payment.BillerTxRef!)))
        {
            discrepancies.Add(CreateDiscrepancy(
                file, payment, payment.BillerTxRef!, "MissingFromSettlement",
                payment.Status.ToString(), "Missing"));
        }

        file.MarkReconciled();
        await _repository.SaveReportAsync(file, discrepancies, cancellationToken);

        return new ReconciliationReportDto(
            file.Id,
            file.BillerId,
            file.SettlementDate,
            file.TotalRecords,
            discrepancies.Select(item => new ReconciliationDiscrepancyDto(
                item.PaymentId,
                item.BillerTxRef,
                item.DiscrepancyType,
                item.PaylinkState,
                item.BillerStatus,
                item.ResolutionStatus)).ToArray());
    }

    private static void Validate(ReconcileSettlementCommand command)
    {
        if (command.BillerId == Guid.Empty)
            throw new ApplicationValidationException("Biller id is required.");
        if (string.IsNullOrWhiteSpace(command.FileName) || command.FileName.Trim().Length > 255)
            throw new ApplicationValidationException("A file name of at most 255 characters is required.");
        if (command.Entries is null)
            throw new ApplicationValidationException("Settlement entries are required.");

        var references = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var entry in command.Entries)
        {
            if (entry is null
                || string.IsNullOrWhiteSpace(entry.BillerTransactionReference)
                || entry.BillerTransactionReference.Trim().Length > 128)
                throw new ApplicationValidationException("Each settlement entry needs a transaction reference of at most 128 characters.");
            if (string.IsNullOrWhiteSpace(entry.Status) || entry.Status.Trim().Length > 100)
                throw new ApplicationValidationException("Each settlement entry needs a status of at most 100 characters.");
            if (entry.BillAmount <= 0)
                throw new ApplicationValidationException("Settlement bill amounts must be greater than zero.");
            if (!references.Add(entry.BillerTransactionReference.Trim()))
                throw new ApplicationValidationException("A settlement file cannot contain duplicate transaction references.");
        }
    }

    private static ReconciliationDiscrepancy CreateDiscrepancy(
        SettlementFile file,
        Payment? payment,
        string reference,
        string type,
        string payLinkState,
        string billerStatus) => new(
            Guid.NewGuid(), file.Id, payment?.Id, reference, type, payLinkState, billerStatus);

    private static bool StatusMatches(PaymentStatus status, string billerStatus)
    {
        if (SuccessfulStatuses.Contains(billerStatus))
            return status == PaymentStatus.Completed;
        if (FailedStatuses.Contains(billerStatus))
            return status is PaymentStatus.Failed or PaymentStatus.Refunded;
        if (PendingStatuses.Contains(billerStatus))
            return status is PaymentStatus.SentToBiller or PaymentStatus.Unknown or PaymentStatus.FundsHeld;
        return false;
    }
}
