using LocalFinance.Application.Contracts.Pdf;

namespace LocalFinance.Application.Contracts.Imports;

public sealed record PdfImportPreviewDto(
    Guid PreviewId,
    Guid LedgerId,
    Guid AccountId,
    string AccountName,
    Guid InstitutionId,
    string InstitutionName,
    string SourceSha256,
    IReadOnlyList<ExtractedTransactionDto> Transactions,
    string? InstitutionWarning = null);
