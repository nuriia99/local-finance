using LocalFinance.Application.Contracts.Finance;
using LocalFinance.Application.Contracts.Suggestions;
using LocalFinance.Domain.Categories;
using LocalFinance.Domain.Ledgers;
using LocalFinance.Domain.RepositoryContracts;
using LocalFinance.Domain.Transactions;
using LocalFinance.XCutting;

namespace LocalFinance.Application.Impl.Suggestions;

public sealed class CategorySuggestionService(
    ICategorySuggestionModel suggestionModel,
    ICategoryRepository categories,
    ITransactionRepository transactions,
    ILedgerRepository ledgers,
    IUnitOfWork unitOfWork) : ICategorySuggestionService
{
    public async Task<OperationResult<IReadOnlyList<CategorySuggestionDto>>> ListAsync(
        DateOnly today,
        CancellationToken cancellationToken)
    {
        var data = await LoadCandidateDataAsync(today, cancellationToken);
        if (data.Candidates.Count == 0)
        {
            return OperationResult<IReadOnlyList<CategorySuggestionDto>>.Success([]);
        }

        var modelResult = await suggestionModel.SuggestAsync(BuildRequest(data), cancellationToken);
        if (modelResult.IsFailure)
        {
            return OperationResult<IReadOnlyList<CategorySuggestionDto>>.Failure(modelResult.Error!);
        }

        return OperationResult<IReadOnlyList<CategorySuggestionDto>>.Success(
            BuildSuggestions(data, modelResult.Value!));
    }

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

    private async Task<CandidateData> LoadCandidateDataAsync(DateOnly today, CancellationToken cancellationToken)
    {
        var allLedgers = await ledgers.ListAsync(cancellationToken);
        var allCategories = await categories.ListAsync(cancellationToken);
        var fromDate = today.AddMonths(-6);
        var candidates = (await transactions.ListAsync(cancellationToken))
            .Where(transaction => transaction.Kind == TransactionKind.Normal
                && transaction.AmountCents < 0
                && transaction.Date >= fromDate
                && transaction.Date <= today)
            .OrderByDescending(transaction => transaction.Date)
            .Take(500)
            .ToArray();

        return new CandidateData(
            allLedgers.ToDictionary(ledger => ledger.Id),
            allCategories.GroupBy(category => category.LedgerId)
                .ToDictionary(
                    group => group.Key,
                    group => group.Select(category => category.Name).ToHashSet(StringComparer.OrdinalIgnoreCase)),
            candidates);
    }

    private static CategorySuggestionRequest BuildRequest(CandidateData data) =>
        new(data.Candidates
            .Select(transaction => new CategorySuggestionTransaction(
                transaction.Id,
                transaction.LedgerId,
                data.Ledgers.GetValueOrDefault(transaction.LedgerId)?.Name ?? "Desconocido",
                transaction.Date,
                transaction.Description,
                transaction.AmountCents))
            .ToArray());

    private static IReadOnlyList<CategorySuggestionDto> BuildSuggestions(
        CandidateData data,
        IReadOnlyList<CategorySuggestionProposal> proposals)
    {
        var candidatesById = data.Candidates.ToDictionary(transaction => transaction.Id);
        var existingNames = data.CategoriesByLedger;
        var suggestions = new List<CategorySuggestionDto>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var proposal in proposals)
        {
            if (!IsValidProposal(proposal, data, candidatesById, seen, out var normalizedName, out var matched))
            {
                continue;
            }

            if (existingNames.GetValueOrDefault(proposal.LedgerId)?.Contains(normalizedName) == true)
            {
                continue;
            }

            seen.Add($"{proposal.LedgerId:N}|{normalizedName}");
            suggestions.Add(new CategorySuggestionDto(
                proposal.LedgerId,
                data.Ledgers[proposal.LedgerId].Name,
                normalizedName,
                string.IsNullOrWhiteSpace(proposal.Reason) ? "Sugerencia del modelo local." : proposal.Reason.Trim(),
                matched.Sum(transaction => -transaction.AmountCents),
                matched
                    .OrderByDescending(transaction => transaction.Date)
                    .Take(5)
                    .Select(transaction => new CategorySuggestionSampleDto(
                        transaction.Id,
                        transaction.Date,
                        transaction.Description,
                        transaction.AmountCents))
                    .ToArray()));
        }

        return suggestions
            .OrderByDescending(suggestion => suggestion.TotalAmountCents)
            .ThenBy(suggestion => suggestion.Name, StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }

    private static bool IsValidProposal(
        CategorySuggestionProposal proposal,
        CandidateData data,
        IReadOnlyDictionary<Guid, Transaction> candidatesById,
        HashSet<string> seen,
        out string normalizedName,
        out IReadOnlyList<Transaction> matched)
    {
        normalizedName = proposal.Name?.Trim() ?? string.Empty;
        matched = [];
        if (string.IsNullOrWhiteSpace(normalizedName)
            || normalizedName.Length > Category.MaxNameLength
            || !data.Ledgers.ContainsKey(proposal.LedgerId)
            || proposal.TransactionIds is null
            || seen.Contains($"{proposal.LedgerId:N}|{normalizedName}"))
        {
            return false;
        }

        var validTransactions = proposal.TransactionIds
            .Distinct()
            .Select(id => candidatesById.GetValueOrDefault(id))
            .Where(transaction => transaction is not null && transaction.LedgerId == proposal.LedgerId)
            .Select(transaction => transaction!)
            .ToArray();
        if (validTransactions.Length == 0)
        {
            return false;
        }

        matched = validTransactions;
        return true;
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

    private sealed record CandidateData(
        IReadOnlyDictionary<Guid, Ledger> Ledgers,
        IReadOnlyDictionary<Guid, HashSet<string>> CategoriesByLedger,
        IReadOnlyList<Transaction> Candidates);
}
