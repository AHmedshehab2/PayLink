using PayLink.Domain.Common;
using PayLink.Domain.Enums;
using PayLink.Domain.Exceptions;

namespace PayLink.Domain.Entities;

public class SettlementFile : BaseEntity
{
    public Guid BillerId { get; private set; }
    public DateOnly SettlementDate { get; private set; }
    public string FileName { get; private set; } = null!;
    public int TotalRecords { get; private set; }
    public SettlementFileStatus Status { get; private set; }
    public DateTimeOffset ImportedAt { get; private set; }

    public Biller? Biller { get; private set; }

    private readonly List<ReconciliationDiscrepancy> _discrepancies = new();
    public IReadOnlyCollection<ReconciliationDiscrepancy> Discrepancies => _discrepancies.AsReadOnly();

    private SettlementFile() { }

    public SettlementFile(Guid id, Guid billerId, DateOnly settlementDate, string fileName, int totalRecords)
        : base(id)
    {
        if (billerId == Guid.Empty)
            throw new DomainValidationException("Biller id is required.");
        if (string.IsNullOrWhiteSpace(fileName))
            throw new DomainValidationException("File name is required.");
        if (totalRecords < 0)
            throw new DomainValidationException("Total records cannot be negative.");

        BillerId = billerId;
        SettlementDate = settlementDate;
        FileName = fileName.Trim();
        TotalRecords = totalRecords;
        Status = SettlementFileStatus.Imported;
        ImportedAt = DateTimeOffset.UtcNow;
    }

    public void MarkReconciled()
    {
        Status = SettlementFileStatus.Reconciled;
    }
}