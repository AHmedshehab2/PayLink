namespace PayLink.Application.Billers.DTOs;

public sealed record BillInquiryDto(
    Guid ServiceId,
    string BillerName,
    string ServiceName,
    decimal BillAmount,
    decimal ServiceFee,
    decimal TotalPayable);
