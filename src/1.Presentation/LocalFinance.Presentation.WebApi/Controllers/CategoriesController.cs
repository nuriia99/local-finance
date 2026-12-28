using LocalFinance.Application.Contracts.Finance;
using LocalFinance.Application.Contracts.Ledgers;
using LocalFinance.Application.Contracts.Suggestions;
using LocalFinance.Presentation.WebApi.Extensions;
using LocalFinance.Presentation.WebApi.ViewModels;

using Microsoft.AspNetCore.Mvc;

namespace LocalFinance.Presentation.WebApi.Controllers;

public sealed class CategoriesController(
    ICategoryService categoryService,
    ILedgerService ledgerService,
    ICategorySuggestionService suggestionService) : Controller
{
    [HttpGet("/categories")]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var categories = await categoryService.ListAsync(cancellationToken);
        var ledgers = await ledgerService.ListAsync(cancellationToken);
        var ledgerNames = ledgers.ToDictionary(ledger => ledger.Id, ledger => ledger.Name);
        var suggestions = await suggestionService.ListAsync(DateOnly.FromDateTime(DateTime.Today), cancellationToken);

        var model = new CategoriesViewModel
        {
            Categories = categories.Select(category => new CategoryRowViewModel
            {
                Category = category,
                LedgerName = ledgerNames.GetValueOrDefault(category.LedgerId) ?? "Desconocido"
            }).ToArray(),
            Ledgers = ledgers,
            Suggestions = suggestions.IsSuccess ? suggestions.Value! : [],
            SuggestionError = suggestions.Error?.Message
        };
        return View(model);
    }

    [HttpPost("/categories/create")]
    public async Task<IActionResult> Create(
        [FromForm] Guid ledgerId,
        [FromForm] string name,
        CancellationToken cancellationToken)
    {
        var result = await categoryService.CreateAsync(ledgerId, name, cancellationToken);
        return this.RedirectWithResult(nameof(Index), result, "Categoria creada.");
    }

    [HttpPost("/categories/suggestions/accept")]
    public async Task<IActionResult> AcceptSuggestion(
        [FromForm] Guid ledgerId,
        [FromForm] string name,
        [FromForm] Guid[] transactionIds,
        CancellationToken cancellationToken)
    {
        var result = await suggestionService.AcceptAsync(ledgerId, name, transactionIds, cancellationToken);
        return this.RedirectWithResult(nameof(Index), result, "Categoria creada y movimientos asignados.");
    }
}
