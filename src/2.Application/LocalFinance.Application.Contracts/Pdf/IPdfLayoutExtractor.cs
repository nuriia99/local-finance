using LocalFinance.XCutting;

namespace LocalFinance.Application.Contracts.Pdf;

public interface IPdfLayoutExtractor
{
    Task<OperationResult<PdfWorkerResponseDto>> ExtractAsync(byte[] pdfBytes, CancellationToken cancellationToken);
}
