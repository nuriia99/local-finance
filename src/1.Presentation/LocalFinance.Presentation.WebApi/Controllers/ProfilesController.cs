using LocalFinance.Application.Contracts.Profiles;
using LocalFinance.Presentation.WebApi.ViewModels;

using Microsoft.AspNetCore.Mvc;

namespace LocalFinance.Presentation.WebApi.Controllers;

public sealed class ProfilesController(IProfileService profileService) : Controller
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
        SetTempMessage(result.IsSuccess, result.IsSuccess ? "Perfil creado." : result.Error!.Message);
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("/profiles/delete")]
    public async Task<IActionResult> Delete(
        [FromForm] Guid profileId,
        CancellationToken cancellationToken)
    {
        var result = await profileService.DeleteAsync(profileId, cancellationToken);
        SetTempMessage(result.IsSuccess, result.IsSuccess ? "Perfil eliminado." : result.Error!.Message);
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("/profiles/demo/reset")]
    public async Task<IActionResult> ResetDemo(CancellationToken cancellationToken)
    {
        var result = await profileService.ResetDemoAsync(cancellationToken);
        SetTempMessage(result.IsSuccess, result.IsSuccess ? "Perfil demo reseteado." : result.Error!.Message);
        return RedirectToAction(nameof(Index));
    }

    private void SetTempMessage(bool isSuccess, string message)
    {
        TempData[isSuccess ? "Message" : "Error"] = message;
    }
}
