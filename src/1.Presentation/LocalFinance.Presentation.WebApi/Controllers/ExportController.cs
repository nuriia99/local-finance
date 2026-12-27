using LocalFinance.Application.Contracts.Export;
using LocalFinance.Presentation.WebApi.Extensions;

using Microsoft.AspNetCore.Mvc;

namespace LocalFinance.Presentation.WebApi.Controllers;

public sealed class ExportController(IExportService exportService) : Controller
{
    [HttpGet("/export")]
    public IActionResult Index() => View();

    [HttpGet("/export/json")]
    public Task<IActionResult> Json(CancellationToken cancellationToken) =>
        DownloadAsync(exportService.ExportJsonAsync, cancellationToken);

    [HttpGet("/export/csv")]
    public Task<IActionResult> Csv(CancellationToken cancellationToken) =>
        DownloadAsync(exportService.ExportTransactionsCsvAsync, cancellationToken);

    private async Task<IActionResult> DownloadAsync(
        Func<CancellationToken, Task<LocalFinance.XCutting.OperationResult<ExportFileDto>>> exportAsync,
        CancellationToken cancellationToken)
    {
        var result = await exportAsync(cancellationToken);
        if (result.IsFailure)
        {
            return this.RedirectWithResult(nameof(Index), result, "Exportacion generada.");
        }

        var file = result.Value!;
        return File(file.Content, file.ContentType, file.FileName);
    }
}
