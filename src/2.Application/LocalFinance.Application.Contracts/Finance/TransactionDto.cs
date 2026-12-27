using LocalFinance.Domain.Transactions;

namespace LocalFinance.Application.Contracts.Finance;

public sealed record TransactionDto(
    Guid Id,
    Guid LedgerId,
    Guid AccountId,
    DateOnly Date,
    string Description,
    long AmountCents,
    TransactionKind Kind,
    Guid? CategoryId,
    Guid? TransferGroupId,
    TransferKind? TransferKind);
