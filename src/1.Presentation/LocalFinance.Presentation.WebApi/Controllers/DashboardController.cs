using LocalFinance.Application.Contracts.Dashboard;
using LocalFinance.Application.Contracts.Imports;
using LocalFinance.Application.Contracts.Profiles;
using LocalFinance.Domain.Profiles;
using LocalFinance.Presentation.WebApi.ViewModels;

using Microsoft.AspNetCore.Mvc;

namespace LocalFinance.Presentation.WebApi.Controllers;

public sealed class DashboardController(
    IDashboardService dashboardService,
    IProfileService profileService,
    IUpdateStatusService updateStatusService) : Controller
{
    [HttpGet("/")]
    public async Task<IActionResult> Index([FromQuery] Guid[]? profileIds, CancellationToken cancellationToken)
    {
        var profiles = await profileService.ListAsync(cancellationToken);
        var selected = profileIds is { Length: > 0 }
            ? profileIds
            : profiles.Where(profile => profile.Kind == ProfileKind.Real).Select(profile => profile.Id).ToArray();

        var today = DateOnly.FromDateTime(DateTime.Today);
        var result = await dashboardService.GetAsync(selected, today, cancellationToken);
        var updateStatus = await updateStatusService.GetStatusAsync(today, cancellationToken);

        var model = new DashboardViewModel
        {
            Profiles = profiles,
            SelectedProfileIds = selected,
            Dashboard = result.IsSuccess ? result.Value : null,
            UpdateStatus = updateStatus,
            Error = result.Error?.Message
        };

        return View(model);
    }
}
