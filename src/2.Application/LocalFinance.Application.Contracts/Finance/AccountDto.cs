using LocalFinance.Domain.Accounts;

namespace LocalFinance.Application.Contracts.Finance;

public sealed record AccountDto(
    Guid Id,
    Guid LedgerId,
    Guid? InstitutionId,
    string Name,
    AccountType Type,
    long OpeningBalanceCents);
