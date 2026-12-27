using LocalFinance.Application.Contracts.Finance;
using LocalFinance.Application.Contracts.Imports;
using LocalFinance.Presentation.WebApi.Extensions;
using LocalFinance.Presentation.WebApi.Mappers;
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
        var uploadError = ValidateUpload(file);
        if (uploadError is not null)
        {
            TempData["Error"] = uploadError;
            return RedirectToAction(nameof(Index));
        }

        await using var stream = new MemoryStream();
        await file!.CopyToAsync(stream, cancellationToken);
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

        return View("Preview", ImportPreviewMapper.ToViewModel(result.Value!));
    }

    [HttpPost("/imports/confirm")]
    public async Task<IActionResult> Confirm(
        [FromForm] ConfirmImportFormModel form,
        CancellationToken cancellationToken)
    {
        var (rows, error) = ImportPreviewMapper.BuildRows(form.Rows);
        if (error is not null)
        {
            return View("Preview", ImportPreviewMapper.ToErrorViewModel(form, error));
        }

        var result = await pdfImportService.ConfirmAsync(form.PreviewId, rows, cancellationToken);
        if (result.IsFailure)
        {
            TempData["Error"] = result.Error?.Message ?? "No se pudo confirmar la importacion.";
            return RedirectToAction(nameof(Index));
        }

        return this.RedirectWithResult(nameof(Index), result, "Importacion completada.");
    }

    private static string? ValidateUpload(IFormFile? file) =>
        file is null || file.Length == 0
            ? "Selecciona un PDF."
            : file.Length > MaxUploadBytes
                ? "El PDF supera el tamano permitido."
                : null;
}
