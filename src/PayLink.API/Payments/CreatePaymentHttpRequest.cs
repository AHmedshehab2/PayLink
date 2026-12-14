namespace PayLink.API.Payments;

public sealed record CreatePaymentHttpRequest(
    string CustomerId,
    string BillerCode,
    decimal BillAmount,
    decimal Fee);
