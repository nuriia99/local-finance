using LocalFinance.Application.Contracts.Export;
using LocalFinance.XCutting;

namespace LocalFinance.Application.Impl.Export;

public sealed class ExportService(ExportDataLoader loader) : IExportService
{
    private const string JsonContentType = "application/json";
    private const string CsvContentType = "text/csv; charset=utf-8";

    public Task<OperationResult<ExportFileDto>> ExportJsonAsync(CancellationToken cancellationToken) =>
        CreateAsync(
            "localfinance-export",
            ".json",
            JsonContentType,
            data => JsonExportBuilder.Build(data, DateTimeOffset.UtcNow),
            cancellationToken);

    public Task<OperationResult<ExportFileDto>> ExportTransactionsCsvAsync(CancellationToken cancellationToken) =>
        CreateAsync(
            "localfinance-movimientos",
            ".csv",
            CsvContentType,
            TransactionCsvExporter.Build,
            cancellationToken);

    private async Task<OperationResult<ExportFileDto>> CreateAsync(
        string baseFileName,
        string extension,
        string contentType,
        Func<ExportData, byte[]> buildContent,
        CancellationToken cancellationToken)
    {
        try
        {
            var data = await loader.LoadAsync(cancellationToken);
            var now = DateTimeOffset.UtcNow;
            var fileName = $"{baseFileName}-{now:yyyyMMdd-HHmmss}{extension}";
            return OperationResult<ExportFileDto>.Success(
                new ExportFileDto(fileName, contentType, buildContent(data)));
        }
        catch (Exception)
        {
            return OperationResult<ExportFileDto>.Failure("export_failed", "No se pudieron exportar los datos.");
        }
    }
}
