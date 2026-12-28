using LocalFinance.Application.Contracts.Imports;
using LocalFinance.Presentation.WebApi.ViewModels;

using Microsoft.AspNetCore.Mvc;

namespace LocalFinance.Presentation.WebApi.Controllers;

public sealed class UpdatesController(IUpdateStatusService updateStatusService) : Controller
{
    [HttpGet("/updates")]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var model = new UpdatesViewModel
        {
            Status = await updateStatusService.GetStatusAsync(DateOnly.FromDateTime(DateTime.Today), cancellationToken)
        };
        return View(model);
    }
}
