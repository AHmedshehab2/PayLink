namespace PayLink.Application.Payments;

public sealed record CreatePaymentRequest(
    string CustomerId,
    string IdempotencyKey,
    string BillerCode,
    decimal BillAmount,
    decimal Fee);
