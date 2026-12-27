using LocalFinance.XCutting;

namespace LocalFinance.Application.Contracts.Pdf;

public sealed record PdfWorkerWordDto(string Text, double X, double Y, double Width, double Height);

public sealed record PdfWorkerPageDto(int Number, double Width, double Height, IReadOnlyList<PdfWorkerWordDto> Words);

public sealed record PdfWorkerResponseDto(
    int ProtocolVersion,
    string Status,
    string? ErrorCode,
    IReadOnlyList<PdfWorkerPageDto>? Pages);

public sealed record ExtractedTransactionDto(
    DateOnly Date,
    string Description,
    long AmountCents,
    long? BalanceCents);

public interface IPdfLayoutExtractor
{
    Task<OperationResult<PdfWorkerResponseDto>> ExtractAsync(byte[] pdfBytes, CancellationToken cancellationToken);
}

public interface IPdfStatementExtractor
{
    OperationResult<IReadOnlyList<ExtractedTransactionDto>> Extract(PdfWorkerResponseDto response);
}
