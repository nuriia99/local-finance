using System.Globalization;

using LocalFinance.Application.Contracts.Finance;
using LocalFinance.Application.Contracts.Imports;
using LocalFinance.Application.Contracts.Pdf;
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

        var preview = result.Value!;
        var rows = preview.Transactions.Select(ToFormRow).ToList();
        rows.Add(new ImportRowFormModel());
        return View("Preview", new ImportPreviewViewModel
        {
            PreviewId = preview.PreviewId,
            AccountName = preview.AccountName,
            InstitutionName = preview.InstitutionName,
            Rows = rows
        });
    }

    [HttpPost("/imports/confirm")]
    public async Task<IActionResult> Confirm(
        [FromForm] ConfirmImportFormModel form,
        CancellationToken cancellationToken)
    {
        var (rows, error) = BuildRows(form.Rows);
        if (error is not null)
        {
            return View("Preview", new ImportPreviewViewModel
            {
                PreviewId = form.PreviewId,
                AccountName = form.AccountName,
                InstitutionName = form.InstitutionName,
                Rows = form.Rows,
                Error = error
            });
        }

        var result = await pdfImportService.ConfirmAsync(form.PreviewId, rows, cancellationToken);
        if (result.IsFailure)
        {
            TempData["Error"] = result.Error?.Message ?? "No se pudo confirmar la importacion.";
            return RedirectToAction(nameof(Index));
        }

        return this.RedirectWithResult(nameof(Index), result, "Importacion completada.");
    }

    private static ImportRowFormModel ToFormRow(ExtractedTransactionDto row) =>
        new()
        {
            Date = row.Date,
            Description = row.Description,
            Amount = FormatCents(row.AmountCents),
            Balance = row.BalanceCents is { } balance ? FormatCents(balance) : null
        };

    private static string FormatCents(long cents) =>
        (cents / 100m).ToString("0.00", CultureInfo.InvariantCulture);

    private static (IReadOnlyList<ExtractedTransactionDto> Rows, string? Error) BuildRows(
        IReadOnlyList<ImportRowFormModel>? inputRows)
    {
        var rows = new List<ExtractedTransactionDto>();
        if (inputRows is null)
        {
            return (rows, "La importacion necesita al menos un movimiento.");
        }

        for (var index = 0; index < inputRows.Count; index++)
        {
            var row = inputRows[index];
            if (row.Remove)
            {
                continue;
            }

            var isEmpty = row.Date is null
                && string.IsNullOrWhiteSpace(row.Description)
                && string.IsNullOrWhiteSpace(row.Amount)
                && string.IsNullOrWhiteSpace(row.Balance);
            if (isEmpty)
            {
                continue;
            }

            var rowNumber = index + 1;
            if (row.Date is null)
            {
                return (rows, $"Fila {rowNumber}: la fecha es obligatoria.");
            }

            if (string.IsNullOrWhiteSpace(row.Description))
            {
                return (rows, $"Fila {rowNumber}: el concepto es obligatorio.");
            }

            if (!Money.TryToCents(row.Amount, out var amountCents) || amountCents == 0)
            {
                return (rows, $"Fila {rowNumber}: el importe no es valido.");
            }

            long? balanceCents = null;
            if (!string.IsNullOrWhiteSpace(row.Balance))
            {
                if (!Money.TryToCents(row.Balance, out var parsedBalance))
                {
                    return (rows, $"Fila {rowNumber}: el saldo no es valido.");
                }

                balanceCents = parsedBalance;
            }

            rows.Add(new ExtractedTransactionDto(
                row.Date.Value,
                row.Description.Trim(),
                amountCents,
                balanceCents));
        }

        return rows.Count == 0
            ? (rows, "La importacion necesita al menos un movimiento.")
            : (rows, null);
    }
}
