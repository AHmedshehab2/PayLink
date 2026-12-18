using PayLink.Application.Billers;
using PayLink.Application.Common.Exceptions;
using PayLink.Application.Payments.DTOs;
using PayLink.Domain.Entities;
using PayLink.Domain.Enums;
using PayLink.Domain.Exceptions;

namespace PayLink.Application.Payments;

public sealed class InitiatePaymentHandler : IInitiatePaymentHandler
{
    private readonly IPaymentCommandRepository _paymentRepository;
    private readonly IInquireBillHandler _inquireBillHandler;
    private readonly IPaymentRiskChecker _riskChecker;

    public InitiatePaymentHandler(
        IPaymentCommandRepository paymentRepository,
        IInquireBillHandler inquireBillHandler,
        IPaymentRiskChecker riskChecker)
    {
        _paymentRepository = paymentRepository;
        _inquireBillHandler = inquireBillHandler;
        _riskChecker = riskChecker;
    }

    public async Task<PaymentDto> HandleAsync(
        InitiatePaymentCommand command,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);
        Validate(command);

        var idempotencyKey = command.IdempotencyKey.Trim();
        var existing = await _paymentRepository.FindByCustomerAndIdempotencyKeyAsync(
            command.CustomerId, idempotencyKey, cancellationToken);
        if (existing is not null)
            return ToDto(existing);

        var context = await _paymentRepository.GetInitiationContextAsync(
            command.CustomerId, command.AgentId, cancellationToken);
        if (context is null)
            throw new ApplicationNotFoundException("The customer wallet or payment account was not found.");

        ValidateCustomer(context.Customer);
        ValidateAgent(context.Agent, command.AgentId);

        var inquiry = await _inquireBillHandler.HandleAsync(
            new InquireBillQuery(
                command.ServiceId,
                new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
                {
                    ["accountId"] = command.AccountIdentifier.Trim()
                }),
            cancellationToken);

        if (inquiry.BillAmount is < 5m or > 10_000m)
            throw new ApplicationValidationException("Bill amount must be between 5 and 10,000 EGP.");

        var paymentId = Guid.NewGuid();
        var paymentReference = $"PL-{Guid.NewGuid():N}";
        var payment = new Payment(
            paymentId,
            paymentReference,
            idempotencyKey,
            context.Wallet.Id,
            command.AgentId,
            command.ServiceId,
            command.AccountIdentifier,
            inquiry.BillAmount,
            inquiry.ServiceFee);

        var dailyTotal = context.CustomerPaymentTotalSinceUtcMidnight + payment.TotalAmount;
        if (dailyTotal > context.Customer.GetDailyPaymentLimit())
        {
            payment.Reject(
                $"This payment exceeds the customer's daily limit of {context.Customer.GetDailyPaymentLimit():0.00} EGP.");
        }
        else
        {
            var riskRejection = await _riskChecker.GetRejectionReasonAsync(
                context.Customer, payment, cancellationToken);
            if (!string.IsNullOrWhiteSpace(riskRejection))
            {
                payment.Reject(riskRejection);
            }
            else
            {
                try
                {
                    context.Wallet.PlaceHold(payment.Id, payment.TotalAmount, payment.Reference);
                    payment.MarkFundsHeld();
                }
                catch (InsufficientFundsException)
                {
                    payment.Reject("The wallet does not have enough available funds.");
                }
            }
        }

        var savedPayment = await _paymentRepository.CreatePaymentAndWalletChangesAsync(
            payment, context.Wallet, cancellationToken);
        return ToDto(savedPayment);
    }

    private static void Validate(InitiatePaymentCommand command)
    {
        if (command.CustomerId == Guid.Empty)
            throw new ApplicationValidationException("Customer id is required.");
        if (command.ServiceId == Guid.Empty)
            throw new ApplicationValidationException("Biller service id is required.");
        if (command.AgentId == Guid.Empty)
            throw new ApplicationValidationException("Agent id cannot be empty.");
        if (string.IsNullOrWhiteSpace(command.AccountIdentifier)
            || command.AccountIdentifier.Trim().Length > 128)
            throw new ApplicationValidationException("Account identifier is required and must not exceed 128 characters.");
        if (string.IsNullOrWhiteSpace(command.IdempotencyKey)
            || command.IdempotencyKey.Trim().Length > 128)
            throw new ApplicationValidationException("Idempotency key is required and must not exceed 128 characters.");
    }

    private static void ValidateCustomer(User customer)
    {
        if (customer.Role != UserRole.Customer)
            throw new ApplicationForbiddenException("Only a customer account can own the payment wallet.");
        if (customer.IsBlockedAt(DateTimeOffset.UtcNow))
            throw new ApplicationForbiddenException("This customer account is blocked from making payments.");
    }

    private static void ValidateAgent(User? agent, Guid? agentId)
    {
        if (!agentId.HasValue)
            return;
        if (agent is null || agent.Id != agentId || agent.Role != UserRole.Agent)
            throw new ApplicationForbiddenException("The requesting agent account is not authorized.");
        if (agent.IsBlockedAt(DateTimeOffset.UtcNow))
            throw new ApplicationForbiddenException("This agent account is blocked from making payments.");
    }

    internal static PaymentDto ToDto(Payment payment) => new(
        payment.Id,
        payment.Reference,
        payment.BillerServiceId,
        payment.BillerService?.Name,
        payment.BillAmount,
        payment.ServiceFee,
        payment.TotalAmount,
        payment.Status,
        payment.FailureReason,
        payment.CreatedAt,
        payment.UpdatedAt);
}
