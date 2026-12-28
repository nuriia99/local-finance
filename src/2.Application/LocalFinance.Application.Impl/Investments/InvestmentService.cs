using LocalFinance.Application.Contracts.Investments;
using LocalFinance.Application.Impl.Investments.Mappers;
using LocalFinance.Domain.Investments;
using LocalFinance.Domain.Ledgers;
using LocalFinance.Domain.RepositoryContracts;
using LocalFinance.XCutting;

namespace LocalFinance.Application.Impl.Investments;

public sealed class InvestmentService(
    IInvestmentRepository investments,
    IInvestmentValuationRepository valuations,
    ILedgerRepository ledgers,
    ICategoryRepository categories,
    ITransactionRepository transactions,
    IUnitOfWork unitOfWork) : IInvestmentService
{
    public async Task<IReadOnlyList<InvestmentPortfolioDto>> ListPortfoliosAsync(CancellationToken cancellationToken)
    {
        var allLedgers = await ledgers.ListAsync(cancellationToken);
        var allInvestments = await investments.ListAsync(cancellationToken);
        var allValuations = await valuations.ListAsync(cancellationToken);
        var allTransactions = await transactions.ListAsync(cancellationToken);
        var allCategories = await categories.ListAsync(cancellationToken);
        return InvestmentPortfolioCalculator.Calculate(
            allLedgers,
            allInvestments,
            allValuations,
            allTransactions,
            allCategories);
    }

    public async Task<OperationResult<InvestmentDto>> CreateAsync(
        Guid ledgerId,
        string name,
        InvestmentKind kind,
        CancellationToken cancellationToken)
    {
        var nameError = InvestmentInputValidator.ValidateName(name);
        if (nameError is not null)
        {
            return OperationResult<InvestmentDto>.Failure(nameError);
        }

        var ledger = await ledgers.GetByIdAsync(ledgerId, cancellationToken);
        if (ledger is null)
        {
            return OperationResult<InvestmentDto>.Failure("ledger_not_found", "El ledger no existe.");
        }

        if (ledger.Kind is not (LedgerKind.Personal or LedgerKind.Demo))
        {
            return OperationResult<InvestmentDto>.Failure("investment_ledger_not_personal", "Las inversiones solo pueden estar en ledgers personales.");
        }

        var existing = await investments.ListAsync(cancellationToken);
        if (existing.Any(investment => investment.LedgerId == ledgerId
            && string.Equals(investment.Name, name.Trim(), StringComparison.OrdinalIgnoreCase)))
        {
            return OperationResult<InvestmentDto>.Failure("investment_name_duplicate", "Ya existe una inversion con ese nombre en el ledger.");
        }

        var investment = Investment.Create(ledgerId, name, kind);
        await investments.AddAsync(investment, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return OperationResult<InvestmentDto>.Success(InvestmentMapper.Map(investment, null));
    }

    public async Task<OperationResult<InvestmentDto>> AddValuationAsync(
        Guid investmentId,
        DateOnly date,
        long valueCents,
        DateOnly today,
        CancellationToken cancellationToken)
    {
        var valueError = InvestmentInputValidator.ValidateValuation(valueCents, date, today);
        if (valueError is not null)
        {
            return OperationResult<InvestmentDto>.Failure(valueError);
        }

        var investment = await investments.GetByIdAsync(investmentId, cancellationToken);
        if (investment is null)
        {
            return OperationResult<InvestmentDto>.Failure("investment_not_found", "La inversion no existe.");
        }

        var valuation = InvestmentValuation.Create(investmentId, date, valueCents);
        await valuations.AddAsync(valuation, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        var allValuations = await valuations.ListAsync(cancellationToken);
        var latest = allValuations
            .Where(item => item.InvestmentId == investmentId)
            .OrderByDescending(item => item.Date)
            .ThenByDescending(item => item.CreatedAt)
            .First();
        return OperationResult<InvestmentDto>.Success(InvestmentMapper.Map(investment, latest));
    }
}
