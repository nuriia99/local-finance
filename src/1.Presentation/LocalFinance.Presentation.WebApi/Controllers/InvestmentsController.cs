using LocalFinance.Application.Contracts.Investments;
using LocalFinance.Application.Contracts.Ledgers;
using LocalFinance.Domain.Ledgers;
using LocalFinance.Presentation.WebApi.Extensions;
using LocalFinance.Presentation.WebApi.ViewModels;

using Microsoft.AspNetCore.Mvc;

namespace LocalFinance.Presentation.WebApi.Controllers;

public sealed class InvestmentsController(
    IInvestmentService investmentService,
    ILedgerService ledgerService) : Controller
{
    [HttpGet("/investments")]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var portfolios = await investmentService.ListPortfoliosAsync(cancellationToken);
        var ledgers = (await ledgerService.ListAsync(cancellationToken))
            .Where(ledger => ledger.Kind is LedgerKind.Personal or LedgerKind.Demo)
            .ToArray();
        return View(new InvestmentsViewModel
        {
            Portfolios = portfolios,
            Ledgers = ledgers
        });
    }

    [HttpPost("/investments/create")]
    public async Task<IActionResult> Create(
        [FromForm] CreateInvestmentFormModel form,
        CancellationToken cancellationToken)
    {
        var result = await investmentService.CreateAsync(form.LedgerId, form.Name, form.Kind, cancellationToken);
        return this.RedirectWithResult(nameof(Index), result, "Inversion creada.");
    }

    [HttpPost("/investments/valuation")]
    public async Task<IActionResult> AddValuation(
        [FromForm] AddValuationFormModel form,
        CancellationToken cancellationToken)
    {
        var result = await investmentService.AddValuationAsync(
            form.InvestmentId,
            form.Date,
            Money.ToCents(form.Value),
            DateOnly.FromDateTime(DateTime.Today),
            cancellationToken);
        return this.RedirectWithResult(nameof(Index), result, "Valoracion registrada.");
    }
}
