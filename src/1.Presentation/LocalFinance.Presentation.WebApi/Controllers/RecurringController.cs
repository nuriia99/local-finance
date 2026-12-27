using LocalFinance.Application.Contracts.Finance;
using LocalFinance.Application.Contracts.Ledgers;
using LocalFinance.Application.Contracts.Recurring;
using LocalFinance.Presentation.WebApi.Extensions;
using LocalFinance.Presentation.WebApi.ViewModels;

using Microsoft.AspNetCore.Mvc;

namespace LocalFinance.Presentation.WebApi.Controllers;

public sealed class RecurringController(
    IRecurringPlanService recurringPlanService,
    ILedgerService ledgerService,
    IAccountService accountService,
    ICategoryService categoryService) : Controller
{
    [HttpGet("/recurring")]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        var model = new RecurringViewModel
        {
            Plans = await recurringPlanService.ListAsync(cancellationToken),
            Candidates = await recurringPlanService.DetectCandidatesAsync(today, cancellationToken),
            Ledgers = await ledgerService.ListAsync(cancellationToken),
            Accounts = await accountService.ListAsync(cancellationToken),
            Categories = await categoryService.ListAsync(cancellationToken)
        };
        return View(model);
    }

    [HttpPost("/recurring/create")]
    public async Task<IActionResult> Create(
        [FromForm] CreateRecurringPlanFormModel form,
        CancellationToken cancellationToken)
    {
        var request = new CreateRecurringPlanRequest(
            form.LedgerId,
            form.Kind,
            form.Name,
            Money.ToCents(form.Amount),
            form.DayOfMonth,
            form.StartDate,
            form.NextDueDate,
            form.FromAccountId,
            form.ToAccountId,
            form.CategoryId,
            form.IsJointContribution);
        var result = await recurringPlanService.CreateAsync(request, cancellationToken);
        return this.RedirectWithResult(nameof(Index), result, "Plan recurrente creado.");
    }

    [HttpPost("/recurring/toggle")]
    public async Task<IActionResult> Toggle(
        [FromForm] Guid planId,
        [FromForm] bool isActive,
        CancellationToken cancellationToken)
    {
        var result = await recurringPlanService.SetActiveAsync(planId, isActive, cancellationToken);
        return this.RedirectWithResult(nameof(Index), result, "Plan recurrente actualizado.");
    }
}
