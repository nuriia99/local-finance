using LocalFinance.Application.Contracts.Finance;
using LocalFinance.Application.Contracts.Ledgers;
using LocalFinance.Presentation.WebApi.ViewModels;

using Microsoft.AspNetCore.Mvc;

namespace LocalFinance.Presentation.WebApi.Controllers;

public sealed class CategoriesController(
    ICategoryService categoryService,
    ILedgerService ledgerService) : Controller
{
    [HttpGet("/categories")]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var categories = await categoryService.ListAsync(cancellationToken);
        var ledgers = await ledgerService.ListAsync(cancellationToken);
        var ledgerNames = ledgers.ToDictionary(ledger => ledger.Id, ledger => ledger.Name);

        var model = new CategoriesViewModel
        {
            Categories = categories.Select(category => new CategoryRowViewModel
            {
                Category = category,
                LedgerName = ledgerNames.GetValueOrDefault(category.LedgerId) ?? "Desconocido"
            }).ToArray(),
            Ledgers = ledgers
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
        SetTempMessage(result.IsSuccess, result.IsSuccess ? "Categoria creada." : result.Error!.Message);
        return RedirectToAction(nameof(Index));
    }

    private void SetTempMessage(bool isSuccess, string message)
    {
        TempData[isSuccess ? "Message" : "Error"] = message;
    }
}
