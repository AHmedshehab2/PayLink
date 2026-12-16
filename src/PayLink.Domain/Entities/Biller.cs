using PayLink.Domain.Common;
using PayLink.Domain.Enums;
using PayLink.Domain.Exceptions;

namespace PayLink.Domain.Entities;

public class Biller : BaseEntity
{
    public string Code { get; private set; } = null!;
    public string Name { get; private set; } = null!;
    public BillerCategory Category { get; private set; }
    public string AdapterType { get; private set; } = null!;
    public string BaseUrl { get; private set; } = null!;
    public bool IsActive { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }

    private readonly List<BillerService> _services = new();
    private readonly List<Promotion> _promotions = new();
    public IReadOnlyCollection<BillerService> Services => _services.AsReadOnly();
    public IReadOnlyCollection<Promotion> Promotions => _promotions.AsReadOnly();

    private Biller() { }

    public Biller(Guid id, string code, string name, BillerCategory category, string adapterType, string baseUrl)
        : base(id)
    {
        SetCode(code);
        SetName(name);
        if (string.IsNullOrWhiteSpace(adapterType))
            throw new DomainValidationException("Adapter type is required.");
        if (string.IsNullOrWhiteSpace(baseUrl))
            throw new DomainValidationException("Base URL is required.");

        Category = category;
        AdapterType = adapterType.Trim();
        BaseUrl = baseUrl.Trim();
        IsActive = true;
        CreatedAt = DateTimeOffset.UtcNow;
    }

    public void Update(string name, string adapterType, string baseUrl)
    {
        SetName(name);
        if (string.IsNullOrWhiteSpace(adapterType))
            throw new DomainValidationException("Adapter type is required.");
        if (string.IsNullOrWhiteSpace(baseUrl))
            throw new DomainValidationException("Base URL is required.");
        AdapterType = adapterType.Trim();
        BaseUrl = baseUrl.Trim();
    }

    public void Activate() => IsActive = true;
    public void Disable() => IsActive = false;

    private void SetCode(string code)
    {
        if (string.IsNullOrWhiteSpace(code))
            throw new DomainValidationException("Biller code is required.");
        Code = code.Trim().ToUpperInvariant();
    }

    private void SetName(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainValidationException("Biller name is required.");
        Name = name.Trim();
    }
}