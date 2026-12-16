
namespace PayLink.Domain.Billers;

public sealed class Biller
{
    private readonly List<BillerService> _services = [];

    public Guid Id { get; }

    public string Code { get; private set; }
    public string Name { get; private set; }
    public bool IsActive { get; private set; } = true;

    public IReadOnlyList<BillerService> Services =>
        _services.AsReadOnly();

    public Biller(Guid id, string code, string name)
    {
        if (id == Guid.Empty)
            throw new ArgumentException("Biller id is required.", nameof(id));

        if (string.IsNullOrWhiteSpace(code))
            throw new ArgumentException("Biller code is required.", nameof(code));

        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Biller name is required.", nameof(name));

        Id = id;
        Code = code;
        Name = name;
    }

    public void Update(string code, string name)
    {
        if (string.IsNullOrWhiteSpace(code))
            throw new ArgumentException("Biller code is required.", nameof(code));

        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Biller name is required.", nameof(name));

        Code = code;
        Name = name;
    }

    public void AddService(BillerService service)
    {
        ArgumentNullException.ThrowIfNull(service);

        if (service.BillerId != Id)
            throw new ArgumentException(
                "Service does not belong to this biller.",
                nameof(service));

        if (_services.Any(s => s.Id == service.Id))
            throw new ArgumentException("Service already exists.");

        if (_services.Any(s => s.Code == service.Code))
            throw new ArgumentException("Service code already exists.");

        _services.Add(service);
    }

    public void Enable() => IsActive = true;

    public void Disable() => IsActive = false;
}
