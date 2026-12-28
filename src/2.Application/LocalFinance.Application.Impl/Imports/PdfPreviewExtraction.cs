using LocalFinance.Application.Contracts.Pdf;

namespace LocalFinance.Application.Impl.Imports;

internal sealed record PdfPreviewExtraction(
    IReadOnlyList<ExtractedTransactionDto> Rows,
    string? InstitutionWarning);
