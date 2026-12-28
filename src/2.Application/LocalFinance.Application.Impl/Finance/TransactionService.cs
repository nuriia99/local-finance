using LocalFinance.Application.Contracts.Finance;
using LocalFinance.Application.Impl.Finance.Mappers;
using LocalFinance.Application.Impl.Rules;
using LocalFinance.Domain.RepositoryContracts;
using LocalFinance.Domain.Transactions;
using LocalFinance.XCutting;

namespace LocalFinance.Application.Impl.Finance;

public sealed class TransactionService(
    ITransactionRepository transactions,
    IAccountRepository accounts,
    ICategoryRepository categories,
    IUnitOfWork unitOfWork,
    ICategorizationRuleRepository rules,
    CategorizationRuleApplier ruleApplier,
    TransferValidator transferValidator) : ITransactionService
{
    public async Task<IReadOnlyList<TransactionDto>> ListAsync(CancellationToken cancellationToken)
    {
        var all = await transactions.ListAsync(cancellationToken);
        return all
            .OrderByDescending(transaction => transaction.Date)
            .ThenByDescending(transaction => transaction.CreatedAt)
            .Select(TransactionMapper.Map)
            .ToArray();
    }

    public Task<OperationResult<TransactionDto>> AddExpenseAsync(
        Guid accountId,
        Guid? categoryId,
        DateOnly date,
        string description,
        long amountCents,
        CancellationToken cancellationToken) =>
        AddNormalAsync(accountId, categoryId, date, description, amountCents, isExpense: true, cancellationToken);

    public Task<OperationResult<TransactionDto>> AddIncomeAsync(
        Guid accountId,
        Guid? categoryId,
        DateOnly date,
        string description,
        long amountCents,
        CancellationToken cancellationToken) =>
        AddNormalAsync(accountId, categoryId, date, description, amountCents, isExpense: false, cancellationToken);

    public async Task<OperationResult> AddTransferAsync(
        Guid fromAccountId,
        Guid toAccountId,
        TransferKind transferKind,
        DateOnly date,
        string description,
        long amountCents,
        CancellationToken cancellationToken)
    {
        var inputError = TransactionInputValidator.ValidateAmountAndDescription(amountCents, description);
        if (inputError is not null)
        {
            return OperationResult.Failure(inputError);
        }

        var contextResult = await transferValidator.ValidateAsync(fromAccountId, toAccountId, transferKind, cancellationToken);
        if (contextResult.IsFailure)
        {
            return OperationResult.Failure(contextResult.Error!);
        }

        var context = contextResult.Value!;
        var transferGroupId = Guid.NewGuid();
        var normalizedDescription = description.Trim();
        var outgoing = Transaction.CreateTransferLeg(
            context.FromLedger.Id,
            context.FromAccount.Id,
            date,
            normalizedDescription,
            -amountCents,
            transferGroupId,
            transferKind);
        var incoming = Transaction.CreateTransferLeg(
            context.ToLedger.Id,
            context.ToAccount.Id,
            date,
            normalizedDescription,
            amountCents,
            transferGroupId,
            transferKind);

        await transactions.AddRangeAsync([outgoing, incoming], cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return OperationResult.Success();
    }

    private async Task<OperationResult<TransactionDto>> AddNormalAsync(
        Guid accountId,
        Guid? categoryId,
        DateOnly date,
        string description,
        long amountCents,
        bool isExpense,
        CancellationToken cancellationToken)
    {
        var inputError = TransactionInputValidator.ValidateAmountAndDescription(amountCents, description);
        if (inputError is not null)
        {
            return OperationResult<TransactionDto>.Failure(inputError);
        }

        var account = await accounts.GetByIdAsync(accountId, cancellationToken);
        if (account is null)
        {
            return OperationResult<TransactionDto>.Failure("account_not_found", "La cuenta no existe.");
        }

        var categoryError = await ValidateCategoryAsync(account.LedgerId, categoryId, cancellationToken);
        if (categoryError is not null)
        {
            return OperationResult<TransactionDto>.Failure(categoryError);
        }

        var transaction = isExpense
            ? Transaction.CreateExpense(account.LedgerId, account.Id, date, description.Trim(), amountCents, categoryId)
            : Transaction.CreateIncome(account.LedgerId, account.Id, date, description.Trim(), amountCents, categoryId);

        if (categoryId is null)
        {
            await ApplyRulesAsync(transaction, account.LedgerId, cancellationToken);
        }

        await transactions.AddAsync(transaction, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return OperationResult<TransactionDto>.Success(TransactionMapper.Map(transaction));
    }

    private async Task<OperationError?> ValidateCategoryAsync(
        Guid ledgerId,
        Guid? categoryId,
        CancellationToken cancellationToken)
    {
        if (categoryId is not { } selectedCategoryId)
        {
            return null;
        }

        var category = await categories.GetByIdAsync(selectedCategoryId, cancellationToken);
        return category is null || category.LedgerId != ledgerId
            ? new OperationError("category_not_found", "La categoria no existe en el ledger de la cuenta.")
            : null;
    }

    private async Task ApplyRulesAsync(
        Transaction transaction,
        Guid ledgerId,
        CancellationToken cancellationToken)
    {
        var activeRules = (await rules.ListAsync(cancellationToken))
            .Where(rule => rule.LedgerId == ledgerId && rule.IsActive)
            .ToArray();
        if (activeRules.Length > 0)
        {
            await ruleApplier.ApplyAsync([transaction], activeRules, cancellationToken);
        }
    }
}
