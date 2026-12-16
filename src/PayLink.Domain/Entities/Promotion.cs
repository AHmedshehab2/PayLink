using PayLink.Domain.Common;
using PayLink.Domain.Exceptions;

namespace PayLink.Domain.Entities;

public class Promotion : BaseEntity
{
    public Guid BillerId { get; private set; }
    public string Name { get; private set; } = null!;
    public DateTimeOffset StartDate { get; private set; }
    public DateTimeOffset EndDate { get; private set; }
    public bool IsActive { get; private set; }
    public Guid CreatedBy { get; private set; }

    public Biller? Biller { get; private set; }
    public User? Creator { get; private set; }

    private Promotion() { }

    public Promotion(Guid id, Guid billerId, string name, DateTimeOffset startDate, DateTimeOffset endDate, Guid createdBy)
        : base(id)
    {
        if (billerId == Guid.Empty)
            throw new DomainValidationException("Biller id is required.");
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainValidationException("Promotion name is required.");
        if (endDate < startDate)
            throw new DomainValidationException("Promotion end date must be after start date.");
        if (createdBy == Guid.Empty)
            throw new DomainValidationException("Created by user id is required.");

        BillerId = billerId;
        Name = name.Trim();
        StartDate = startDate;
        EndDate = endDate;
        IsActive = true;
        CreatedBy = createdBy;
    }

    public bool IsEffectiveAt(DateTimeOffset now)
    {
        return IsActive && now >= StartDate && now <= EndDate;
    }

    public void Deactivate() => IsActive = false;
}