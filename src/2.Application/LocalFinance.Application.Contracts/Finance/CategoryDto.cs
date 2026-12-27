namespace LocalFinance.Application.Contracts.Finance;

public sealed record CategoryDto(Guid Id, Guid LedgerId, string Name);
