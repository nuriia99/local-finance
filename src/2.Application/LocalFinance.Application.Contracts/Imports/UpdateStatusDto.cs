namespace LocalFinance.Application.Contracts.Imports;

public sealed record UpdateStatusDto(
    DateTimeOffset? LastImportAt,
    IReadOnlyList<InstitutionUpdateStatusDto> Institutions,
    IReadOnlyList<InstitutionUpdateStatusDto> PendingInstitutions);
