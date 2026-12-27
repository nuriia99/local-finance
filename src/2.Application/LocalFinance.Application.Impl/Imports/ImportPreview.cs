using LocalFinance.Application.Contracts.Pdf;

namespace LocalFinance.Application.Impl.Imports;

public sealed record ImportPreview(
    Guid Id,
    Guid LedgerId,
    Guid AccountId,
    string AccountName,
    Guid InstitutionId,
    string InstitutionName,
    string SourceSha256,
    IReadOnlyList<ExtractedTransactionDto> Transactions,
    DateTimeOffset CreatedAt);
