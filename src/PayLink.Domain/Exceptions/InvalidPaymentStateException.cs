namespace PayLink.Domain.Exceptions;

public sealed class InvalidPaymentStateException : DomainException
{
    public InvalidPaymentStateException(string currentState, string targetState)
        : base($"Cannot move payment from {currentState} to {targetState}.")
    {
    }
}