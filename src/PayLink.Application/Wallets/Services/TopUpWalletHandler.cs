using PayLink.Application.Common.Exceptions;
using PayLink.Application.Accounts;
using PayLink.Application.Wallets.DTOs;
using PayLink.Domain.Enums;
using PayLink.Domain.Entities;
using System.Text.Json;

namespace PayLink.Application.Wallets;

public sealed class TopUpWalletHandler : ITopUpWalletHandler
{
    private readonly IWalletTopUpRepository _walletRepository;
    private readonly ISimulatedCardProcessor _cardProcessor;
    private readonly IUserRepository _userRepository;

    public TopUpWalletHandler(
        IWalletTopUpRepository walletRepository,
        ISimulatedCardProcessor cardProcessor,
        IUserRepository userRepository)
    {
        _walletRepository = walletRepository;
        _cardProcessor = cardProcessor;
        _userRepository = userRepository;
    }

    public async Task<WalletTopUpDto> HandleAsync(
        TopUpWalletCommand command,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);
        Validate(command);

        var actor = await _userRepository.GetByIdAsync(command.InitiatedByUserId, cancellationToken)
            ?? throw new ApplicationNotFoundException("Initiating user was not found.");
        if (actor.Status != UserStatus.Active)
            throw new ApplicationForbiddenException("Blocked users cannot initiate wallet top-ups.");
        if (!await _walletRepository.CustomerHasWalletAsync(command.CustomerId, cancellationToken))
            throw new ApplicationNotFoundException("Wallet was not found for this customer.");

        Guid? agentId = null;
        string externalReference;
        switch (command.Method)
        {
            case TopUpMethod.Card:
                if (actor.Id != command.CustomerId || actor.Role != UserRole.Customer)
                    throw new ApplicationForbiddenException("Card top-ups can only be initiated by the wallet owner.");

                var charge = await _cardProcessor.ChargeAsync(
                    command.CustomerId, command.Amount, cancellationToken);
                if (!charge.Approved)
                    throw new ApplicationConflictException("The simulated card charge was declined.");
                if (string.IsNullOrWhiteSpace(charge.ExternalReference))
                    throw new InvalidOperationException("An approved card charge must include an external reference.");
                externalReference = charge.ExternalReference;
                break;

            case TopUpMethod.AgentCash:
                if (actor.Role != UserRole.Agent)
                    throw new ApplicationForbiddenException("Only an active agent can record a cash top-up.");
                if (string.IsNullOrWhiteSpace(command.ExternalReference))
                    throw new ApplicationValidationException("A cash receipt reference is required.");
                agentId = actor.Id;
                externalReference = command.ExternalReference.Trim();
                break;

            default:
                throw new ApplicationValidationException("Unsupported top-up method.");
        }

        var wallet = await _walletRepository.GetByCustomerIdForUpdateAsync(
            command.CustomerId, cancellationToken)
            ?? throw new ApplicationNotFoundException("Wallet was not found for this customer.");

        var topUp = wallet.TopUp(command.Amount, command.Method, externalReference, agentId);
        var auditLog = new AuditLog(
            Guid.NewGuid(), actor.Id,
            actor.Role == UserRole.Agent ? AuditActorType.Agent : AuditActorType.Customer,
            "WalletToppedUp", nameof(Wallet), wallet.Id.ToString(),
            $"Wallet top-up recorded through {command.Method}.",
            JsonSerializer.Serialize(new
            {
                amount = topUp.Amount,
                method = topUp.Method.ToString(),
                externalReference = topUp.ExternalRef,
                topUpId = topUp.Id
            }));
        await _walletRepository.SaveAsync(wallet, auditLog, cancellationToken);

        return new WalletTopUpDto(
            topUp.Id,
            wallet.Id,
            topUp.Amount,
            topUp.Method,
            topUp.ExternalRef,
            topUp.Status,
            topUp.CreatedAt);
    }

    private static void Validate(TopUpWalletCommand command)
    {
        if (command.CustomerId == Guid.Empty || command.InitiatedByUserId == Guid.Empty)
            throw new ApplicationValidationException("Customer and initiating user IDs are required.");
        if (command.Amount <= 0)
            throw new ApplicationValidationException("Top-up amount must be greater than zero.");
        if (!Enum.IsDefined(command.Method))
            throw new ApplicationValidationException("Unsupported top-up method.");
    }
}
