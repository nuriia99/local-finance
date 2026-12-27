namespace LocalFinance.Application.Contracts.Export;

public sealed record ExportFileDto(
    string FileName,
    string ContentType,
    byte[] Content);
