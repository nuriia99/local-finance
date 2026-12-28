namespace LocalFinance.Application.Contracts.Imports;

public sealed record InstitutionUpdateStatusDto(
    Guid InstitutionId,
    Guid LedgerId,
    string Name,
    DateTimeOffset? LastImportAt,
    bool IsPending);
