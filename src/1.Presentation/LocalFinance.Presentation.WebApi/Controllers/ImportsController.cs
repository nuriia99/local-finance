using LocalFinance.Application.Contracts.Finance;
using LocalFinance.Application.Contracts.Imports;
using LocalFinance.Application.Contracts.Ledgers;
using LocalFinance.Presentation.WebApi.Extensions;
using LocalFinance.Presentation.WebApi.ViewModels;

using Microsoft.AspNetCore.Mvc;

namespace LocalFinance.Presentation.WebApi.Controllers;

public sealed class ImportsController(
    IPdfImportService pdfImportService,
    IAccountService accountService,
    IInstitutionService institutionService) : Controller
{
    private const int MaxUploadBytes = 20 * 1024 * 1024;

    [HttpGet("/imports")]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var accounts = await accountService.ListAsync(cancellationToken);
        var institutions = await institutionService.ListAsync(cancellationToken);
        var model = new ImportsViewModel
        {
            Accounts = accounts.Where(account => account.InstitutionId is not null).ToArray(),
            Institutions = institutions
        };
        return View(model);
    }

    [HttpPost("/imports/preview")]
    [RequestSizeLimit(MaxUploadBytes)]
    public async Task<IActionResult> Preview(
        [FromForm] Guid accountId,
        IFormFile? file,
        CancellationToken cancellationToken)
    {
        if (file is null || file.Length == 0)
        {
            TempData["Error"] = "Selecciona un PDF.";
            return RedirectToAction(nameof(Index));
        }

        if (file.Length > MaxUploadBytes)
        {
            TempData["Error"] = "El PDF supera el tamano permitido.";
            return RedirectToAction(nameof(Index));
        }

        await using var stream = new MemoryStream();
        await file.CopyToAsync(stream, cancellationToken);
        var result = await pdfImportService.PreviewAsync(
            accountId,
            file.FileName,
            stream.ToArray(),
            cancellationToken);

        if (result.IsFailure)
        {
            TempData["Error"] = result.Error?.Message ?? "No se pudo leer el PDF.";
            return RedirectToAction(nameof(Index));
        }

        return View("Preview", new ImportPreviewViewModel { Preview = result.Value! });
    }

    [HttpPost("/imports/confirm")]
    public async Task<IActionResult> Confirm(
        [FromForm] Guid previewId,
        CancellationToken cancellationToken)
    {
        var result = await pdfImportService.ConfirmAsync(previewId, cancellationToken);
        return this.RedirectWithResult(nameof(Index), result, "Importacion completada.");
    }
}
