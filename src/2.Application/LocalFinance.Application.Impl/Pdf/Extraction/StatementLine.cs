using LocalFinance.Application.Contracts.Pdf;

namespace LocalFinance.Application.Impl.Pdf.Extraction;

internal sealed record StatementLine(IReadOnlyList<PdfWorkerWordDto> Words);
