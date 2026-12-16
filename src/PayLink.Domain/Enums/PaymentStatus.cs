namespace PayLink.Domain.Enums;

public enum PaymentStatus
{
    Initiated,
    FundsHeld,
    Rejected,
    SentToBiller,
    Completed,
    Failed,
    Unknown,
    Refunded
}