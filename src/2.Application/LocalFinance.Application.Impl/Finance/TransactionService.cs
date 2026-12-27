using LocalFinance.Application.Contracts.Finance;
using LocalFinance.Application.Impl.Rules;
using LocalFinance.Domain.Categories;
using LocalFinance.Domain.Ledgers;
using LocalFinance.Domain.RepositoryContracts;
using LocalFinance.Domain.Transactions;
using LocalFinance.XCutting;

namespace LocalFinance.Application.Impl.Finance;

public sealed class TransactionService(
    ITransactionRepository transactions,
    IAccountRepository accounts,
    ILedgerRepository ledgers,
    IJointLedgerRepository jointLedgers,
    ICategoryRepository categories,
    IUnitOfWork unitOfWork,
    ICategorizationRuleRepository rules,
    CategorizationRuleApplier ruleApplier) : ITransactionService
{
    public async Task<IReadOnlyList<TransactionDto>> ListAsync(CancellationToken cancellationToken)
    {
        var all = await transactions.ListAsync(cancellationToken);
        return all
            .OrderByDescending(transaction => transaction.Date)
            .ThenByDescending(transaction => transaction.CreatedAt)
            .Select(ToDto)
            .ToArray();
    }

    public Task<OperationResult<TransactionDto>> AddExpenseAsync(
        Guid accountId,
        Guid? categoryId,
        DateOnly date,
        string description,
        long amountCents,
        CancellationToken cancellationToken)
    {
        return AddNormalAsync(accountId, categoryId, date, description, amountCents, isExpense: true, cancellationToken);
    }

    public Task<OperationResult<TransactionDto>> AddIncomeAsync(
        Guid accountId,
        Guid? categoryId,
        DateOnly date,
        string description,
        long amountCents,
        CancellationToken cancellationToken)
    {
        return AddNormalAsync(accountId, categoryId, date, description, amountCents, isExpense: false, cancellationToken);
    }

    public async Task<OperationResult> AddTransferAsync(
        Guid fromAccountId,
        Guid toAccountId,
        TransferKind transferKind,
        DateOnly date,
        string description,
        long amountCents,
        CancellationToken cancellationToken)
    {
        if (amountCents <= 0)
        {
            return OperationResult.Failure("transaction_amount_invalid", "El importe debe ser mayor que cero.");
        }

        var descriptionError = ValidateDescription(description);
        if (descriptionError is not null)
        {
            return OperationResult.Failure(descriptionError);
        }

        if (fromAccountId == toAccountId)
        {
            return OperationResult.Failure("transfer_same_account", "La cuenta de origen y destino deben ser distintas.");
        }

        var fromAccount = await accounts.GetByIdAsync(fromAccountId, cancellationToken);
        var toAccount = await accounts.GetByIdAsync(toAccountId, cancellationToken);
        if (fromAccount is null || toAccount is null)
        {
            return OperationResult.Failure("account_not_found", "Una de las cuentas no existe.");
        }

        var fromLedger = await ledgers.GetByIdAsync(fromAccount.LedgerId, cancellationToken);
        var toLedger = await ledgers.GetByIdAsync(toAccount.LedgerId, cancellationToken);
        if (fromLedger is null || toLedger is null)
        {
            return OperationResult.Failure("ledger_not_found", "El ledger de una cuenta no existe.");
        }

        if (transferKind == TransferKind.JointContribution)
        {
            if (fromLedger.Kind != LedgerKind.Personal || toLedger.Kind != LedgerKind.Joint)
            {
                return OperationResult.Failure("joint_contribution_invalid", "La aportacion debe salir de un ledger personal y entrar en una conjunta.");
            }

            if (fromLedger.OwnerProfileId is not { } ownerId ||
                !await jointLedgers.IsMemberAsync(toLedger.Id, ownerId, cancellationToken))
            {
                return OperationResult.Failure("joint_member_invalid", "El titular de la cuenta personal no es miembro de la conjunta.");
            }
        }
        else
        {
            if (fromLedger.Id != toLedger.Id)
            {
                return OperationResult.Failure("internal_transfer_same_ledger", "Una transferencia interna debe mover dinero dentro del mismo ledger.");
            }
        }

        var transferGroupId = Guid.NewGuid();
        var normalizedDescription = description.Trim();
        var outgoing = Transaction.CreateTransferLeg(
            fromLedger.Id,
            fromAccount.Id,
            date,
            normalizedDescription,
            -amountCents,
            transferGroupId,
            transferKind);
        var incoming = Transaction.CreateTransferLeg(
            toLedger.Id,
            toAccount.Id,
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
        if (amountCents <= 0)
        {
            return OperationResult<TransactionDto>.Failure("transaction_amount_invalid", "El importe debe ser mayor que cero.");
        }

        var descriptionError = ValidateDescription(description);
        if (descriptionError is not null)
        {
            return OperationResult<TransactionDto>.Failure(descriptionError);
        }

        var account = await accounts.GetByIdAsync(accountId, cancellationToken);
        if (account is null)
        {
            return OperationResult<TransactionDto>.Failure("account_not_found", "La cuenta no existe.");
        }

        if (categoryId is { } categoryToUse)
        {
            var category = await categories.GetByIdAsync(categoryToUse, cancellationToken);
            if (category is null || category.LedgerId != account.LedgerId)
            {
                return OperationResult<TransactionDto>.Failure("category_not_found", "La categoria no existe en el ledger de la cuenta.");
            }
        }

        var transaction = isExpense
            ? Transaction.CreateExpense(account.LedgerId, account.Id, date, description.Trim(), amountCents, categoryId)
            : Transaction.CreateIncome(account.LedgerId, account.Id, date, description.Trim(), amountCents, categoryId);

        if (categoryId is null)
        {
            var activeRules = (await rules.ListAsync(cancellationToken))
                .Where(rule => rule.LedgerId == account.LedgerId && rule.IsActive)
                .ToArray();
            if (activeRules.Length > 0)
            {
                await ruleApplier.ApplyAsync([transaction], activeRules, cancellationToken);
            }
        }

        await transactions.AddAsync(transaction, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return OperationResult<TransactionDto>.Success(ToDto(transaction));
    }

    private static OperationError? ValidateDescription(string description)
    {
        if (string.IsNullOrWhiteSpace(description))
        {
            return new OperationError("transaction_description_required", "La descripcion es obligatoria.");
        }

        if (description.Trim().Length > Transaction.MaxDescriptionLength)
        {
            return new OperationError("transaction_description_too_long", $"La descripcion no puede superar {Transaction.MaxDescriptionLength} caracteres.");
        }

        return null;
    }

    private static TransactionDto ToDto(Transaction transaction) =>
        new(
            transaction.Id,
            transaction.LedgerId,
            transaction.AccountId,
            transaction.Date,
            transaction.Description,
            transaction.AmountCents,
            transaction.Kind,
            transaction.CategoryId,
            transaction.TransferGroupId,
            transaction.TransferKind);
}
