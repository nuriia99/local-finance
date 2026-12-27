namespace LocalFinance.Application.Contracts.Pdf;

public sealed record PdfWorkerResponseDto(
    int ProtocolVersion,
    string Status,
    string? ErrorCode,
    IReadOnlyList<PdfWorkerPageDto>? Pages);
