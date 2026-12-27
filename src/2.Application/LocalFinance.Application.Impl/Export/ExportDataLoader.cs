using LocalFinance.Domain.RepositoryContracts;

namespace LocalFinance.Application.Impl.Export;

public sealed class ExportDataLoader(
    IProfileRepository profiles,
    ILedgerRepository ledgers,
    IJointLedgerRepository jointLedgers,
    IInstitutionRepository institutions,
    IAccountRepository accounts,
    ICategoryRepository categories,
    ITransactionRepository transactions,
    IImportBatchRepository importBatches,
    IRecurringPlanRepository recurringPlans,
    ICategorizationRuleRepository rules,
    IRuleMatchMetricRepository metrics)
{
    public async Task<ExportData> LoadAsync(CancellationToken cancellationToken) =>
        new()
        {
            Profiles = await profiles.ListAsync(cancellationToken),
            Ledgers = await ledgers.ListAsync(cancellationToken),
            JointMembers = await jointLedgers.ListAllMembersAsync(cancellationToken),
            JointShares = await jointLedgers.ListAllSharesAsync(cancellationToken),
            Institutions = await institutions.ListAsync(cancellationToken),
            Accounts = await accounts.ListAsync(cancellationToken),
            Categories = await categories.ListAsync(cancellationToken),
            Transactions = await transactions.ListAsync(cancellationToken),
            ImportBatches = await importBatches.ListAsync(cancellationToken),
            RecurringPlans = await recurringPlans.ListAsync(cancellationToken),
            CategorizationRules = await rules.ListAsync(cancellationToken),
            RuleMatchMetrics = await metrics.ListAsync(cancellationToken)
        };
}
