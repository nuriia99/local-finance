using LocalFinance.XCutting;

namespace LocalFinance.Application.Contracts.Export;

public interface IExportService
{
    Task<OperationResult<ExportFileDto>> ExportJsonAsync(CancellationToken cancellationToken);

    Task<OperationResult<ExportFileDto>> ExportTransactionsCsvAsync(CancellationToken cancellationToken);
}
