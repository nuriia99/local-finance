using LocalFinance.XCutting;

namespace LocalFinance.Application.Contracts.Pdf;

public interface IPdfStatementExtractor
{
    OperationResult<IReadOnlyList<ExtractedTransactionDto>> Extract(PdfWorkerResponseDto response);
}
