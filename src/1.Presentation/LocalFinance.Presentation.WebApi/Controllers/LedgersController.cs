using LocalFinance.Application.Contracts.Ledgers;
using LocalFinance.Application.Contracts.Profiles;
using LocalFinance.Domain.Ledgers;
using LocalFinance.Domain.Profiles;
using LocalFinance.Presentation.WebApi.ViewModels;

using Microsoft.AspNetCore.Mvc;

namespace LocalFinance.Presentation.WebApi.Controllers;

public sealed class LedgersController(
    ILedgerService ledgerService,
    IProfileService profileService) : Controller
{
    [HttpGet("/ledgers")]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var ledgers = await ledgerService.ListAsync(cancellationToken);
        var profiles = await profileService.ListAsync(cancellationToken);
        var rows = new List<LedgerRowViewModel>();

        foreach (var ledger in ledgers)
        {
            var shares = ledger.Kind == LedgerKind.Joint
                ? await ledgerService.ListJointSharesAsync(ledger.Id, cancellationToken)
                : [];
            rows.Add(new LedgerRowViewModel { Ledger = ledger, Shares = shares });
        }

        var model = new LedgersViewModel
        {
            Ledgers = rows,
            RealProfiles = profiles.Where(profile => profile.Kind == ProfileKind.Real).ToArray()
        };
        return View(model);
    }

    [HttpPost("/ledgers/joint/create")]
    public async Task<IActionResult> CreateJoint(
        [FromForm] CreateJointFormModel form,
        CancellationToken cancellationToken)
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        var result = await ledgerService.CreateJointAsync(
            form.Name,
            form.Member1Id,
            form.Member2Id,
            form.Share1Percent * 100,
            form.Share2Percent * 100,
            today,
            today,
            cancellationToken);

        SetTempMessage(result.IsSuccess, result.IsSuccess ? "Conjunta creada." : result.Error!.Message);
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("/ledgers/joint/shares")]
    public async Task<IActionResult> ChangeShares(
        [FromForm] ChangeSharesFormModel form,
        CancellationToken cancellationToken)
    {
        var result = await ledgerService.ChangeJointSharesAsync(
            form.LedgerId,
            form.Member1Id,
            form.Share1Percent * 100,
            form.Member2Id,
            form.Share2Percent * 100,
            form.EffectiveDate,
            DateOnly.FromDateTime(DateTime.Today),
            cancellationToken);

        SetTempMessage(result.IsSuccess, result.IsSuccess ? "Porcentajes actualizados." : result.Error!.Message);
        return RedirectToAction(nameof(Index));
    }

    private void SetTempMessage(bool isSuccess, string message)
    {
        TempData[isSuccess ? "Message" : "Error"] = message;
    }
}
