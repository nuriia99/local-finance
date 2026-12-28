using LocalFinance.Application.Contracts.Investments;
using LocalFinance.Application.Impl.Investments.Mappers;
using LocalFinance.Domain.Accounts;
using LocalFinance.Domain.Categories;
using LocalFinance.Domain.Investments;
using LocalFinance.Domain.Ledgers;
using LocalFinance.Domain.Transactions;

namespace LocalFinance.Application.Impl.Investments;

internal static class InvestmentPortfolioCalculator
{
    public static IReadOnlyList<InvestmentPortfolioDto> Calculate(
        IReadOnlyList<Ledger> ledgers,
        IReadOnlyList<Investment> investments,
        IReadOnlyList<InvestmentValuation> valuations,
        IReadOnlyList<Transaction> transactions,
        IReadOnlyList<Category> categories)
    {
        var latestValuations = valuations
            .GroupBy(valuation => valuation.InvestmentId)
            .ToDictionary(
                group => group.Key,
                group => group
                    .OrderByDescending(valuation => valuation.Date)
                    .ThenByDescending(valuation => valuation.CreatedAt)
                    .First());

        return ledgers
            .Where(ledger => ledger.Kind is LedgerKind.Personal or LedgerKind.Demo)
            .OrderBy(ledger => ledger.Kind == LedgerKind.Demo ? 1 : 0)
            .ThenBy(ledger => ledger.Name, StringComparer.OrdinalIgnoreCase)
            .Select(ledger => BuildPortfolio(ledger, investments, latestValuations, transactions, categories))
            .ToArray();
    }

    private static InvestmentPortfolioDto BuildPortfolio(
        Ledger ledger,
        IReadOnlyList<Investment> investments,
        IReadOnlyDictionary<Guid, InvestmentValuation> latestValuations,
        IReadOnlyList<Transaction> transactions,
        IReadOnlyList<Category> categories)
    {
        var ledgerInvestments = investments
            .Where(investment => investment.LedgerId == ledger.Id)
            .OrderBy(investment => investment.Name, StringComparer.OrdinalIgnoreCase)
            .ToArray();
        var investmentDtos = ledgerInvestments
            .Select(investment => InvestmentMapper.Map(investment, latestValuations.GetValueOrDefault(investment.Id)))
            .ToArray();
        var currentValueCents = investmentDtos.Sum(investment => investment.LatestValueCents ?? 0);

        var investmentCategoryIds = categories
            .Where(category => category.LedgerId == ledger.Id
                && string.Equals(category.Name, Category.DefaultInvestmentName, StringComparison.OrdinalIgnoreCase))
            .Select(category => category.Id)
            .ToHashSet();
        var contributedCents = transactions
            .Where(transaction => transaction.LedgerId == ledger.Id
                && transaction.Kind == TransactionKind.Normal
                && transaction.AmountCents < 0
                && transaction.CategoryId is { } categoryId
                && investmentCategoryIds.Contains(categoryId))
            .Sum(transaction => -transaction.AmountCents);

        return new InvestmentPortfolioDto(
            ledger.Id,
            ledger.Name,
            contributedCents,
            currentValueCents,
            currentValueCents - contributedCents,
            investmentDtos);
    }
}
