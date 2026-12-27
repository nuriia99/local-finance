using LocalFinance.Domain.Ledgers;

namespace LocalFinance.Application.Contracts.Ledgers;

public sealed record LedgerDto(
    Guid Id,
    LedgerKind Kind,
    string Name,
    Guid? OwnerProfileId,
    string? OwnerProfileName);
