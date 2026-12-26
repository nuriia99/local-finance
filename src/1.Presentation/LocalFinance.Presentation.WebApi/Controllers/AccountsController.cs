using LocalFinance.Application.Contracts.Finance;
using LocalFinance.Application.Contracts.Ledgers;
using LocalFinance.Presentation.WebApi.Extensions;
using LocalFinance.Presentation.WebApi.ViewModels;

using Microsoft.AspNetCore.Mvc;

namespace LocalFinance.Presentation.WebApi.Controllers;

public sealed class AccountsController(
    IAccountService accountService,
    IInstitutionService institutionService,
    ILedgerService ledgerService) : Controller
{
    [HttpGet("/accounts")]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var accounts = await accountService.ListAsync(cancellationToken);
        var institutions = await institutionService.ListAsync(cancellationToken);
        var ledgers = await ledgerService.ListAsync(cancellationToken);
        var ledgerNames = ledgers.ToDictionary(ledger => ledger.Id, ledger => ledger.Name);
        var institutionNames = institutions.ToDictionary(institution => institution.Id, institution => institution.Name);

        var rows = accounts.Select(account => new AccountRowViewModel
        {
            Account = account,
            LedgerName = ledgerNames.GetValueOrDefault(account.LedgerId) ?? "Desconocido",
            InstitutionName = account.InstitutionId is { } institutionId
                ? institutionNames.GetValueOrDefault(institutionId)
                : null
        }).ToArray();

        var model = new AccountsViewModel
        {
            Accounts = rows,
            Ledgers = ledgers,
            Institutions = institutions
        };
        return View(model);
    }

    [HttpPost("/accounts/institutions/create")]
    public async Task<IActionResult> CreateInstitution(
        [FromForm] Guid ledgerId,
        [FromForm] string name,
        CancellationToken cancellationToken)
    {
        var result = await institutionService.CreateAsync(ledgerId, name, cancellationToken);
        SetTempMessage(result.IsSuccess, result.IsSuccess ? "Institucion creada." : result.Error!.Message);
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("/accounts/create")]
    public async Task<IActionResult> Create(
        [FromForm] AccountFormModel form,
        CancellationToken cancellationToken)
    {
        Guid? institutionId = form.InstitutionId is { } id && id != Guid.Empty ? id : null;
        var result = await accountService.CreateAsync(
            form.LedgerId,
            institutionId,
            form.Name,
            form.Type,
            Money.ToCents(form.OpeningBalance),
            cancellationToken);
        SetTempMessage(result.IsSuccess, result.IsSuccess ? "Cuenta creada." : result.Error!.Message);
        return RedirectToAction(nameof(Index));
    }

    private void SetTempMessage(bool isSuccess, string message)
    {
        TempData[isSuccess ? "Message" : "Error"] = message;
    }
}
