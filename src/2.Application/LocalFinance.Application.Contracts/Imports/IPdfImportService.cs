using LocalFinance.Application.Contracts.Pdf;
using LocalFinance.XCutting;

namespace LocalFinance.Application.Contracts.Imports;

public interface IPdfImportService
{
    Task<OperationResult<PdfImportPreviewDto>> PreviewAsync(
        Guid accountId,
        string fileName,
        byte[] pdfBytes,
        CancellationToken cancellationToken);

    Task<OperationResult> ConfirmAsync(
        Guid previewId,
        IReadOnlyList<ExtractedTransactionDto> rows,
        CancellationToken cancellationToken);
}
