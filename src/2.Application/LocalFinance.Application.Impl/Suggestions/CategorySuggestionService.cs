using System.Globalization;
using System.Text;

using LocalFinance.Application.Contracts.Finance;
using LocalFinance.Application.Contracts.Suggestions;
using LocalFinance.Domain.Categories;
using LocalFinance.Domain.RepositoryContracts;
using LocalFinance.Domain.Transactions;
using LocalFinance.XCutting;

namespace LocalFinance.Application.Impl.Suggestions;

public sealed class CategorySuggestionService(
    ICategoryRepository categories,
    ITransactionRepository transactions,
    ILedgerRepository ledgers,
    IUnitOfWork unitOfWork) : ICategorySuggestionService
{
    private static readonly (string Keyword, string CategoryName)[] Lexicon =
    [
        ("bizum", "Bizum"),
        ("supermercado", "Compra comida"),
        ("mercado", "Compra comida"),
        ("campo", "Compra comida"),
        ("mercadona", "Compra comida"),
        ("carrefour", "Compra comida"),
        ("lidl", "Compra comida"),
        ("farmacia", "Salud"),
        ("gasolinera", "Transporte"),
        ("repsol", "Transporte"),
        ("cepsa", "Transporte"),
        ("renfe", "Transporte"),
        ("alquiler", "Vivienda"),
        ("hipoteca", "Vivienda"),
        ("iberdrola", "Suministros"),
        ("endesa", "Suministros"),
        ("naturgy", "Suministros"),
        ("netflix", "Ocio"),
        ("spotify", "Ocio"),
        ("cine", "Ocio"),
        ("restaurante", "Ocio")
    ];

    private static readonly HashSet<string> StopWords =
    [
        "pago", "compra", "tarjeta", "transferencia", "recibo", "domiciliacion",
        "movimiento", "cuota", "online", "debito", "credito", "datafono",
        "operacion", "internet", "movil", "para", "desde", "sobre"
    ];

    public async Task<IReadOnlyList<CategorySuggestionDto>> ListAsync(
        DateOnly today,
        CancellationToken cancellationToken)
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

        var suggestions = new List<CategorySuggestionDto>();
        foreach (var ledger in allLedgers)
        {
            var ledgerCategories = allCategories
                .Where(category => category.LedgerId == ledger.Id)
                .Select(category => category.Name)
                .ToHashSet(StringComparer.OrdinalIgnoreCase);
            var groups = new Dictionary<string, SuggestionGroup>(StringComparer.OrdinalIgnoreCase);

            foreach (var transaction in candidates.Where(transaction => transaction.LedgerId == ledger.Id))
            {
                var normalized = Normalize(transaction.Description);
                var suggestionName = FindLexiconName(normalized);
                var reason = "Concepto reconocido en el diccionario local.";
                if (suggestionName is null)
                {
                    var token = ExtractRelevantToken(normalized);
                    if (token is null)
                    {
                        continue;
                    }

                    suggestionName = ToTitleCase(token);
                    reason = "Concepto repetido en movimientos recientes.";
                }

                if (ledgerCategories.Contains(suggestionName))
                {
                    continue;
                }

                if (!groups.TryGetValue(suggestionName, out var group))
                {
                    group = new SuggestionGroup(suggestionName, reason);
                    groups[suggestionName] = group;
                }

                group.Transactions.Add(transaction);
            }

            foreach (var group in groups.Values.Where(group => group.Transactions.Count >= 2))
            {
                var samples = group.Transactions
                    .OrderByDescending(transaction => transaction.Date)
                    .Take(5)
                    .Select(transaction => new CategorySuggestionSampleDto(
                        transaction.Id,
                        transaction.Date,
                        transaction.Description,
                        transaction.AmountCents))
                    .ToArray();

                suggestions.Add(new CategorySuggestionDto(
                    ledger.Id,
                    ledger.Name,
                    group.Name,
                    group.Reason,
                    group.Transactions.Sum(transaction => -transaction.AmountCents),
                    samples));
            }
        }

        return suggestions
            .OrderByDescending(suggestion => suggestion.TotalAmountCents)
            .ThenBy(suggestion => suggestion.Name, StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }

    public async Task<OperationResult<CategoryDto>> AcceptAsync(
        Guid ledgerId,
        string name,
        IReadOnlyCollection<Guid> transactionIds,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return OperationResult<CategoryDto>.Failure("category_name_required", "El nombre de la categoria es obligatorio.");
        }

        var trimmed = name.Trim();
        if (trimmed.Length > Category.MaxNameLength)
        {
            return OperationResult<CategoryDto>.Failure("category_name_too_long", $"El nombre no puede superar {Category.MaxNameLength} caracteres.");
        }

        if (await ledgers.GetByIdAsync(ledgerId, cancellationToken) is null)
        {
            return OperationResult<CategoryDto>.Failure("ledger_not_found", "El ledger no existe.");
        }

        var allCategories = await categories.ListAsync(cancellationToken);
        var category = allCategories.FirstOrDefault(item => item.LedgerId == ledgerId
            && string.Equals(item.Name, trimmed, StringComparison.OrdinalIgnoreCase));

        if (transactionIds.Count == 0)
        {
            return OperationResult<CategoryDto>.Failure("suggestion_transactions_required", "La sugerencia no tiene movimientos de ejemplo.");
        }

        var matchingTransactions = (await transactions.GetByIdsAsync(transactionIds, cancellationToken))
            .Where(transaction => transaction.LedgerId == ledgerId && transaction.Kind == TransactionKind.Normal)
            .ToArray();
        if (matchingTransactions.Length == 0)
        {
            return OperationResult<CategoryDto>.Failure("suggestion_transactions_invalid", "Los movimientos de ejemplo ya no estan disponibles.");
        }

        if (category is null)
        {
            category = Category.Create(ledgerId, trimmed);
            await categories.AddAsync(category, cancellationToken);
        }

        foreach (var transaction in matchingTransactions)
        {
            transaction.AssignCategory(category.Id);
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return OperationResult<CategoryDto>.Success(new CategoryDto(category.Id, category.LedgerId, category.Name));
    }

    private static string? FindLexiconName(string normalized)
    {
        foreach (var (keyword, categoryName) in Lexicon)
        {
            if (normalized.Contains(keyword, StringComparison.Ordinal))
            {
                return categoryName;
            }
        }

        return null;
    }

    private static string? ExtractRelevantToken(string normalized)
    {
        var words = normalized.Split([' ', ',', '.', ';', ':', '-', '/', '(', ')'], StringSplitOptions.RemoveEmptyEntries);
        return words.FirstOrDefault(word => word.Length >= 4 && !StopWords.Contains(word));
    }

    private static string Normalize(string text)
    {
        var decomposed = text.Trim().ToLowerInvariant().Normalize(NormalizationForm.FormD);
        var builder = new StringBuilder(decomposed.Length);
        foreach (var character in decomposed)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(character) != UnicodeCategory.NonSpacingMark)
            {
                builder.Append(character);
            }
        }

        return builder.ToString();
    }

    private static string ToTitleCase(string value) =>
        CultureInfo.InvariantCulture.TextInfo.ToTitleCase(value.ToLowerInvariant());

    private sealed class SuggestionGroup(string name, string reason)
    {
        public string Name { get; } = name;

        public string Reason { get; } = reason;

        public List<Transaction> Transactions { get; } = [];
    }
}
