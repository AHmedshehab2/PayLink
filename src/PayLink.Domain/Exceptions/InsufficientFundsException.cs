namespace PayLink.Domain.Exceptions;

public sealed class InsufficientFundsException : DomainException
{
    public InsufficientFundsException() : base("Insufficient available wallet funds.")
    {
    }
}