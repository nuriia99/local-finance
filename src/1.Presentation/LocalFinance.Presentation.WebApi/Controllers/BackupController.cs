using LocalFinance.Application.Contracts.Backup;
using LocalFinance.Application.Contracts.Storage;
using LocalFinance.Presentation.WebApi.Extensions;
using LocalFinance.Presentation.WebApi.ViewModels;

using Microsoft.AspNetCore.Mvc;

namespace LocalFinance.Presentation.WebApi.Controllers;

public sealed class BackupController(
    IBackupService backupService,
    IStorageLimitService storageLimitService) : Controller
{
    [HttpGet("/backup")]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var model = new BackupViewModel
        {
            Status = await backupService.GetStatusAsync(cancellationToken),
            StorageUsage = await storageLimitService.GetUsageAsync(cancellationToken)
        };
        return View(model);
    }

    [HttpPost("/backup/create")]
    public async Task<IActionResult> Create(CancellationToken cancellationToken)
    {
        var result = await backupService.CreateBackupAsync(cancellationToken);
        var successMessage = result.IsSuccess && result.Value is not null
            ? $"Backup creado: {result.Value.FileName}"
            : "Sin cambios; no se ha creado un backup nuevo.";
        return this.RedirectWithResult(nameof(Index), result, successMessage);
    }

    [HttpPost("/backup/restore")]
    public async Task<IActionResult> Restore([FromForm] string fileName, CancellationToken cancellationToken)
    {
        var result = await backupService.RestoreAsync(fileName, cancellationToken);
        return this.RedirectWithResult(nameof(Index), result, "Backup restaurado. Reinicia la aplicacion.");
    }
}
