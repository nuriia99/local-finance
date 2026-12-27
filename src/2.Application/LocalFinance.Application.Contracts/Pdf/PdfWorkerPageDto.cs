namespace LocalFinance.Application.Contracts.Pdf;

public sealed record PdfWorkerPageDto(int Number, double Width, double Height, IReadOnlyList<PdfWorkerWordDto> Words);
