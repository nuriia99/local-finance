using LocalFinance.Application.Contracts.Pdf;
using LocalFinance.XCutting;

namespace LocalFinance.Application.Contracts.Imports;

public sealed record PdfImportPreviewDto(
    Guid PreviewId,
    Guid LedgerId,
    Guid AccountId,
    string AccountName,
    Guid InstitutionId,
    string InstitutionName,
    string SourceSha256,
    IReadOnlyList<ExtractedTransactionDto> Transactions);

public sealed record InstitutionUpdateStatusDto(
    Guid InstitutionId,
    Guid LedgerId,
    string Name,
    DateTimeOffset? LastImportAt,
    bool IsPending);

public sealed record UpdateStatusDto(
    DateTimeOffset? LastImportAt,
    IReadOnlyList<InstitutionUpdateStatusDto> Institutions,
    IReadOnlyList<InstitutionUpdateStatusDto> PendingInstitutions);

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

public interface IUpdateStatusService
{
    Task<UpdateStatusDto> GetStatusAsync(DateOnly today, CancellationToken cancellationToken);
}
