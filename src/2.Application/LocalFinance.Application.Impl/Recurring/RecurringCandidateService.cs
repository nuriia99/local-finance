using LocalFinance.Application.Contracts.Recurring;
using LocalFinance.Application.Impl.Recurring.Mappers;
using LocalFinance.Domain.Accounts;
using LocalFinance.Domain.Ledgers;
using LocalFinance.Domain.Recurring;
using LocalFinance.Domain.RepositoryContracts;

namespace LocalFinance.Application.Impl.Recurring;

public sealed class RecurringCandidateService(
    ITransactionRepository transactions,
    ILedgerRepository ledgers,
    IAccountRepository accounts,
    IRecurringPlanRepository plans)
{
    public async Task<IReadOnlyList<RecurringCandidateDto>> DetectAsync(
        DateOnly today,
        CancellationToken cancellationToken)
    {
        var allTransactions = await transactions.ListAsync(cancellationToken);
        var allLedgers = (await ledgers.ListAsync(cancellationToken)).ToDictionary(ledger => ledger.Id);
        var allAccounts = (await accounts.ListAsync(cancellationToken)).ToDictionary(account => account.Id);
        var activePlans = (await plans.ListAsync(cancellationToken))
            .Where(plan => plan.IsActive)
            .ToArray();

        var candidates = RecurringCandidateDetector.Detect(allTransactions, activePlans, today);
        return candidates
            .Select(candidate => RecurringCandidateMapper.Map(candidate, allLedgers, allAccounts))
            .ToArray();
    }
}
