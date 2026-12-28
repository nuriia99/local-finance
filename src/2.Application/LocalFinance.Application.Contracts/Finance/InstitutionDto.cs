namespace LocalFinance.Application.Contracts.Finance;

public sealed record InstitutionDto(Guid Id, Guid LedgerId, string Name);
