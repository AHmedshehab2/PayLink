
namespace PayLink.Domain.Billers;

public sealed class RequiredInputField
{
    public string Code { get; }
    public string DisplayName { get; }
    public bool IsRequired { get; }

    public RequiredInputField(
        string code,
        string displayName,
        bool isRequired = true)
    {
        if (string.IsNullOrWhiteSpace(code))
            throw new ArgumentException("Field code is required.", nameof(code));

        if (string.IsNullOrWhiteSpace(displayName))
            throw new ArgumentException("Field display name is required.", nameof(displayName));

        Code = code;
        DisplayName = displayName;
        IsRequired = isRequired;
    }
}
