using LocalFinance.Application.Contracts.Profiles;
using LocalFinance.Presentation.WebApi.ViewModels;

using Microsoft.AspNetCore.Mvc;

namespace LocalFinance.Presentation.WebApi.Controllers;

public sealed class ProfilesController(IProfileService profileService) : LocalFinanceController
{
    [HttpGet("/profiles")]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var model = new ProfilesViewModel
        {
            Profiles = await profileService.ListAsync(cancellationToken)
        };
        return View(model);
    }

    [HttpPost("/profiles/create")]
    public async Task<IActionResult> Create(
        [FromForm] string name,
        CancellationToken cancellationToken)
    {
        var result = await profileService.CreateAsync(name, cancellationToken);
        return RedirectWithResult(nameof(Index), result, "Perfil creado.");
    }

    [HttpPost("/profiles/delete")]
    public async Task<IActionResult> Delete(
        [FromForm] Guid profileId,
        CancellationToken cancellationToken)
    {
        var result = await profileService.DeleteAsync(profileId, cancellationToken);
        return RedirectWithResult(nameof(Index), result, "Perfil eliminado.");
    }

    [HttpPost("/profiles/demo/reset")]
    public async Task<IActionResult> ResetDemo(CancellationToken cancellationToken)
    {
        var result = await profileService.ResetDemoAsync(cancellationToken);
        return RedirectWithResult(nameof(Index), result, "Perfil demo reseteado.");
    }
}
