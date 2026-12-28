using LocalFinance.Application.Contracts.Finance;
using LocalFinance.Application.Contracts.Ledgers;
using LocalFinance.Presentation.WebApi.Extensions;
using LocalFinance.Presentation.WebApi.ViewModels;

using Microsoft.AspNetCore.Mvc;

namespace LocalFinance.Presentation.WebApi.Controllers;

public sealed class TransactionsController(
    ITransactionService transactionService,
    ITransactionCategoryService transactionCategoryService,
    IAccountService accountService,
    ICategoryService categoryService,
    ILedgerService ledgerService) : Controller
{
    [HttpGet("/transactions")]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var transactions = await transactionService.ListAsync(cancellationToken);
        var accounts = await accountService.ListAsync(cancellationToken);
        var categories = await categoryService.ListAsync(cancellationToken);
        var ledgers = await ledgerService.ListAsync(cancellationToken);

        var ledgerNames = ledgers.ToDictionary(ledger => ledger.Id, ledger => ledger.Name);
        var accountNames = accounts.ToDictionary(account => account.Id, account => account.Name);
        var categoryNames = categories.ToDictionary(category => category.Id, category => category.Name);

        var rows = transactions.Select(transaction => new TransactionRowViewModel
        {
            Transaction = transaction,
            LedgerName = ledgerNames.GetValueOrDefault(transaction.LedgerId) ?? "Desconocido",
            AccountName = accountNames.GetValueOrDefault(transaction.AccountId) ?? "Desconocido",
            CategoryName = transaction.CategoryId is { } categoryId
                ? categoryNames.GetValueOrDefault(categoryId)
                : null
        }).ToArray();

        var model = new TransactionsViewModel
        {
            Transactions = rows,
            Accounts = accounts,
            Categories = categories,
            Ledgers = ledgers
        };
        return View(model);
    }

    [HttpPost("/transactions/normal/create")]
    public async Task<IActionResult> CreateNormal(
        [FromForm] ExpenseFormModel form,
        CancellationToken cancellationToken)
    {
        Guid? categoryId = form.CategoryId is { } id && id != Guid.Empty ? id : null;
        var isIncome = string.Equals(form.Kind, "income", StringComparison.OrdinalIgnoreCase);
        var result = isIncome
            ? await transactionService.AddIncomeAsync(
                form.AccountId,
                categoryId,
                form.Date,
                form.Description,
                Money.ToCents(form.Amount),
                cancellationToken)
            : await transactionService.AddExpenseAsync(
                form.AccountId,
                categoryId,
                form.Date,
                form.Description,
                Money.ToCents(form.Amount),
                cancellationToken);

        return this.RedirectWithResult(nameof(Index), result, "Movimiento registrado.");
    }

    [HttpPost("/transactions/transfer/create")]
    public async Task<IActionResult> CreateTransfer(
        [FromForm] TransferFormModel form,
        CancellationToken cancellationToken)
    {
        var result = await transactionService.AddTransferAsync(
            form.FromAccountId,
            form.ToAccountId,
            form.TransferKind,
            form.Date,
            form.Description,
            Money.ToCents(form.Amount),
            cancellationToken);

        return this.RedirectWithResult(nameof(Index), result, "Transferencia registrada.");
    }

    [HttpPost("/transactions/category")]
    public async Task<IActionResult> AssignCategory(
        [FromForm] Guid transactionId,
        [FromForm] Guid? categoryId,
        CancellationToken cancellationToken)
    {
        var result = await transactionCategoryService.AssignCategoryAsync(transactionId, categoryId, cancellationToken);
        return this.RedirectWithResult(nameof(Index), result, "Categoria actualizada.");
    }
}
