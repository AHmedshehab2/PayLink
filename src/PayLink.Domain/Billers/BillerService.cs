
namespace PayLink.Domain.Billers;

public sealed class BillerService
{
    private readonly List<RequiredInputField> _requiredFields = [];

    public Guid Id { get; }
    public Guid BillerId { get; private set; }
    public string Code { get; private set; }
    public string Name { get; private set; }
    public decimal MinimumAmount { get; private set; }
    public decimal MaximumAmount { get; private set; }
    public bool IsActive { get; private set; } = true;

    public IReadOnlyList<RequiredInputField> RequiredFields =>
        _requiredFields.AsReadOnly();

    public BillerService(
        Guid id,
        Guid billerId,
        string code,
        string name,
        decimal minimumAmount,
        decimal maximumAmount)
    {
        if (id == Guid.Empty)
            throw new ArgumentException("Service id is required.", nameof(id));

        if (billerId == Guid.Empty)
            throw new ArgumentException("Biller id is required.", nameof(billerId));

        if (string.IsNullOrWhiteSpace(code))
            throw new ArgumentException("Service code is required.", nameof(code));

        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Service name is required.", nameof(name));

        if (minimumAmount < 0 || maximumAmount < minimumAmount)
            throw new ArgumentException("Invalid amount range.");

        Id = id;
        BillerId = billerId;
        Code = code;
        Name = name;
        MinimumAmount = minimumAmount;
        MaximumAmount = maximumAmount;
    }

    public void Update(
        string code,
        string name,
        decimal minimumAmount,
        decimal maximumAmount)
    {
        if (string.IsNullOrWhiteSpace(code))
            throw new ArgumentException("Service code is required.", nameof(code));

        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Service name is required.", nameof(name));

        if (minimumAmount < 0 || maximumAmount < minimumAmount)
            throw new ArgumentException("Invalid amount range.");

        Code = code;
        Name = name;
        MinimumAmount = minimumAmount;
        MaximumAmount = maximumAmount;
    }

    public void Enable() => IsActive = true;

    public void Disable() => IsActive = false;

    public void AddRequiredField(RequiredInputField field)
    {
        ArgumentNullException.ThrowIfNull(field);

        if (_requiredFields.Any(f => f.Code == field.Code))
            throw new ArgumentException("Field already exists.");

        _requiredFields.Add(field);
    }
}
