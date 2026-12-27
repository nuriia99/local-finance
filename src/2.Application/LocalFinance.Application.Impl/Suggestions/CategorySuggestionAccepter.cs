using LocalFinance.Application.Contracts.Finance;
using LocalFinance.Domain.Categories;
using LocalFinance.Domain.RepositoryContracts;
using LocalFinance.Domain.Transactions;
using LocalFinance.XCutting;

namespace LocalFinance.Application.Impl.Suggestions;

public sealed class CategorySuggestionAccepter(
    ICategoryRepository categories,
    ITransactionRepository transactions,
    ILedgerRepository ledgers,
    IUnitOfWork unitOfWork)
{
    public async Task<OperationResult<CategoryDto>> AcceptAsync(
        Guid ledgerId,
        string name,
        IReadOnlyCollection<Guid> transactionIds,
        CancellationToken cancellationToken)
    {
        var nameError = ValidateName(name, out var normalizedName);
        if (nameError is not null)
        {
            return OperationResult<CategoryDto>.Failure(nameError);
        }

        if (await ledgers.GetByIdAsync(ledgerId, cancellationToken) is null)
        {
            return OperationResult<CategoryDto>.Failure("ledger_not_found", "El ledger no existe.");
        }

        var matchingTransactions = await LoadMatchingTransactionsAsync(ledgerId, transactionIds, cancellationToken);
        if (matchingTransactions.Length == 0)
        {
            return OperationResult<CategoryDto>.Failure("suggestion_transactions_invalid", "Los movimientos de ejemplo ya no estan disponibles.");
        }

        var category = await FindOrCreateCategoryAsync(ledgerId, normalizedName, cancellationToken);
        foreach (var transaction in matchingTransactions)
        {
            transaction.AssignCategory(category.Id);
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return OperationResult<CategoryDto>.Success(new CategoryDto(category.Id, category.LedgerId, category.Name));
    }

    private static OperationError? ValidateName(string name, out string normalizedName)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            normalizedName = string.Empty;
            return new OperationError("category_name_required", "El nombre de la categoria es obligatorio.");
        }

        normalizedName = name.Trim();
        return normalizedName.Length > Category.MaxNameLength
            ? new OperationError("category_name_too_long", $"El nombre no puede superar {Category.MaxNameLength} caracteres.")
            : null;
    }

    private async Task<Category> FindOrCreateCategoryAsync(
        Guid ledgerId,
        string name,
        CancellationToken cancellationToken)
    {
        var existing = (await categories.ListAsync(cancellationToken))
            .FirstOrDefault(category => category.LedgerId == ledgerId
                && string.Equals(category.Name, name, StringComparison.OrdinalIgnoreCase));
        if (existing is not null)
        {
            return existing;
        }

        var category = Category.Create(ledgerId, name);
        await categories.AddAsync(category, cancellationToken);
        return category;
    }

    private async Task<Transaction[]> LoadMatchingTransactionsAsync(
        Guid ledgerId,
        IReadOnlyCollection<Guid> transactionIds,
        CancellationToken cancellationToken)
    {
        if (transactionIds.Count == 0)
        {
            return [];
        }

        return (await transactions.GetByIdsAsync(transactionIds, cancellationToken))
            .Where(transaction => transaction.LedgerId == ledgerId && transaction.Kind == TransactionKind.Normal)
            .ToArray();
    }
}
