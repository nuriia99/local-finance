using LocalFinance.Application.Contracts.Imports;
using LocalFinance.Application.Contracts.Pdf;
using LocalFinance.XCutting;

namespace LocalFinance.Application.Impl.Imports;

public sealed class PdfImportService(
    PdfImportPreviewer previewer,
    PdfImportConfirmer confirmer) : IPdfImportService
{
    public Task<OperationResult<PdfImportPreviewDto>> PreviewAsync(
        Guid accountId,
        string fileName,
        byte[] pdfBytes,
        CancellationToken cancellationToken) =>
        previewer.PreviewAsync(accountId, fileName, pdfBytes, cancellationToken);

    public Task<OperationResult> ConfirmAsync(
        Guid previewId,
        IReadOnlyList<ExtractedTransactionDto> rows,
        CancellationToken cancellationToken) =>
        confirmer.ConfirmAsync(previewId, rows, cancellationToken);
}
