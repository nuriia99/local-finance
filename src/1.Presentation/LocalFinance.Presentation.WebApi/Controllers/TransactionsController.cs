using LocalFinance.Application.Contracts.Finance;
using LocalFinance.Application.Contracts.Ledgers;
using LocalFinance.Presentation.WebApi.Extensions;
using LocalFinance.Presentation.WebApi.ViewModels;

using Microsoft.AspNetCore.Mvc;

namespace LocalFinance.Presentation.WebApi.Controllers;

public sealed class TransactionsController(
    ITransactionService transactionService,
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

        SetTempMessage(result.IsSuccess, result.IsSuccess ? "Movimiento registrado." : result.Error!.Message);
        return RedirectToAction(nameof(Index));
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

        SetTempMessage(result.IsSuccess, result.IsSuccess ? "Transferencia registrada." : result.Error!.Message);
        return RedirectToAction(nameof(Index));
    }

    private void SetTempMessage(bool isSuccess, string message)
    {
        TempData[isSuccess ? "Message" : "Error"] = message;
    }
}
