using LocalFinance.Application.Contracts.Finance;
using LocalFinance.Application.Contracts.Ledgers;
using LocalFinance.Application.Contracts.Rules;
using LocalFinance.Presentation.WebApi.Extensions;
using LocalFinance.Presentation.WebApi.ViewModels;

using Microsoft.AspNetCore.Mvc;

namespace LocalFinance.Presentation.WebApi.Controllers;

public sealed class RulesController(
    ICategorizationRuleService ruleService,
    ILedgerService ledgerService,
    ICategoryService categoryService) : Controller
{
    [HttpGet("/rules")]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var model = new RulesViewModel
        {
            Rules = await ruleService.ListAsync(cancellationToken),
            Ledgers = await ledgerService.ListAsync(cancellationToken),
            Categories = await categoryService.ListAsync(cancellationToken)
        };
        return View(model);
    }

    [HttpPost("/rules/create")]
    public async Task<IActionResult> Create(
        [FromForm] CreateRuleFormModel form,
        CancellationToken cancellationToken)
    {
        var result = await ruleService.CreateAsync(
            form.LedgerId,
            form.Name,
            form.MatchPattern,
            form.CategoryId,
            form.Priority,
            cancellationToken);
        return this.RedirectWithResult(nameof(Index), result, "Regla de categorizacion creada.");
    }

    [HttpPost("/rules/toggle")]
    public async Task<IActionResult> Toggle(
        [FromForm] Guid ruleId,
        [FromForm] bool isActive,
        CancellationToken cancellationToken)
    {
        var result = await ruleService.SetActiveAsync(ruleId, isActive, cancellationToken);
        return this.RedirectWithResult(nameof(Index), result, "Regla actualizada.");
    }

    [HttpPost("/rules/apply")]
    public async Task<IActionResult> Apply(
        [FromForm] Guid ledgerId,
        CancellationToken cancellationToken)
    {
        var result = await ruleService.ApplyRulesAsync(ledgerId, cancellationToken);
        var message = result.IsSuccess
            ? $"Reglas aplicadas: {result.Value} movimientos categorizados."
            : "No se pudieron aplicar las reglas.";
        return this.RedirectWithResult(nameof(Index), result, message);
    }
}
