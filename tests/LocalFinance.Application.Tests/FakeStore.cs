using LocalFinance.Domain.Accounts;
using LocalFinance.Domain.Categories;
using LocalFinance.Domain.Imports;
using LocalFinance.Domain.Institutions;
using LocalFinance.Domain.Investments;
using LocalFinance.Domain.Ledgers;
using LocalFinance.Domain.Profiles;
using LocalFinance.Domain.Recurring;
using LocalFinance.Domain.RepositoryContracts;
using LocalFinance.Domain.Rules;
using LocalFinance.Domain.Transactions;

namespace LocalFinance.Application.Tests;

internal sealed class FakeStore :
    IProfileRepository,
    ILedgerRepository,
    IJointLedgerRepository,
    IAccountRepository,
    IInstitutionRepository,
    ICategoryRepository,
    ITransactionRepository,
    IImportBatchRepository,
    IRecurringPlanRepository,
    ICategorizationRuleRepository,
    IRuleMatchMetricRepository,
    IInvestmentRepository,
    IInvestmentValuationRepository,
    IUnitOfWork
{
    public List<Profile> Profiles { get; } = [];

    public List<Ledger> Ledgers { get; } = [];

    public List<JointMember> Members { get; } = [];

    public List<JointShare> Shares { get; } = [];

    public List<Institution> Institutions { get; } = [];

    public List<Account> Accounts { get; } = [];

    public List<Category> Categories { get; } = [];

    public List<Transaction> Transactions { get; } = [];

    public List<ImportBatch> ImportBatches { get; } = [];

    public List<RecurringPlan> RecurringPlans { get; } = [];

    public List<CategorizationRule> Rules { get; } = [];

    public List<RuleMatchMetric> RuleMatchMetrics { get; } = [];

    public List<Investment> Investments { get; } = [];

    public List<InvestmentValuation> InvestmentValuations { get; } = [];

    public int SaveCount { get; private set; }

    Task<IReadOnlyList<Profile>> IProfileRepository.ListAsync(CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<Profile>>(Profiles.ToArray());

    Task<Profile?> IProfileRepository.GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        Task.FromResult(Profiles.FirstOrDefault(profile => profile.Id == id));

    Task<bool> IProfileRepository.ExistsByNameAsync(string name, CancellationToken cancellationToken) =>
        Task.FromResult(Profiles.Any(profile => string.Equals(profile.Name, name.Trim(), StringComparison.OrdinalIgnoreCase)));

    Task IProfileRepository.AddAsync(Profile profile, CancellationToken cancellationToken)
    {
        Profiles.Add(profile);
        return Task.CompletedTask;
    }

    void IProfileRepository.Remove(Profile profile)
    {
        Profiles.Remove(profile);
        foreach (var ledger in Ledgers.Where(ledger => ledger.OwnerProfileId == profile.Id).ToArray())
        {
            RemoveLedger(ledger);
        }

        Members.RemoveAll(member => member.ProfileId == profile.Id);
        Shares.RemoveAll(share => share.ProfileId == profile.Id);
    }

    Task<IReadOnlyList<Ledger>> ILedgerRepository.ListAsync(CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<Ledger>>(Ledgers.ToArray());

    Task<Ledger?> ILedgerRepository.GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        Task.FromResult(Ledgers.FirstOrDefault(ledger => ledger.Id == id));

    Task<IReadOnlyList<Ledger>> ILedgerRepository.ListByOwnerProfileAsync(Guid profileId, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<Ledger>>(Ledgers.Where(ledger => ledger.OwnerProfileId == profileId).ToArray());

    Task ILedgerRepository.AddAsync(Ledger ledger, CancellationToken cancellationToken)
    {
        Ledgers.Add(ledger);
        return Task.CompletedTask;
    }

    void ILedgerRepository.Remove(Ledger ledger) => RemoveLedger(ledger);

    Task<IReadOnlyList<JointMember>> IJointLedgerRepository.ListAllMembersAsync(CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<JointMember>>(Members.ToArray());

    Task<IReadOnlyList<JointShare>> IJointLedgerRepository.ListAllSharesAsync(CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<JointShare>>(Shares.ToArray());

    Task<IReadOnlyList<JointMember>> IJointLedgerRepository.ListMembersAsync(Guid ledgerId, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<JointMember>>(Members.Where(member => member.LedgerId == ledgerId).ToArray());

    Task<IReadOnlyList<JointShare>> IJointLedgerRepository.ListSharesAsync(Guid ledgerId, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<JointShare>>(Shares.Where(share => share.LedgerId == ledgerId).ToArray());

    Task<bool> IJointLedgerRepository.IsMemberAsync(Guid ledgerId, Guid profileId, CancellationToken cancellationToken) =>
        Task.FromResult(Members.Any(member => member.LedgerId == ledgerId && member.ProfileId == profileId));

    Task<bool> IJointLedgerRepository.HasAnyMembershipAsync(Guid profileId, CancellationToken cancellationToken) =>
        Task.FromResult(Members.Any(member => member.ProfileId == profileId));

    Task IJointLedgerRepository.AddMembersAsync(IReadOnlyCollection<JointMember> members, CancellationToken cancellationToken)
    {
        Members.AddRange(members);
        return Task.CompletedTask;
    }

    Task IJointLedgerRepository.AddSharesAsync(IReadOnlyCollection<JointShare> shares, CancellationToken cancellationToken)
    {
        Shares.AddRange(shares);
        return Task.CompletedTask;
    }

    Task<IReadOnlyList<Account>> IAccountRepository.ListAsync(CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<Account>>(Accounts.ToArray());

    Task<Account?> IAccountRepository.GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        Task.FromResult(Accounts.FirstOrDefault(account => account.Id == id));

    Task IAccountRepository.AddAsync(Account account, CancellationToken cancellationToken)
    {
        Accounts.Add(account);
        return Task.CompletedTask;
    }

    Task<IReadOnlyList<Institution>> IInstitutionRepository.ListAsync(CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<Institution>>(Institutions.ToArray());

    Task<Institution?> IInstitutionRepository.GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        Task.FromResult(Institutions.FirstOrDefault(institution => institution.Id == id));

    Task IInstitutionRepository.AddAsync(Institution institution, CancellationToken cancellationToken)
    {
        Institutions.Add(institution);
        return Task.CompletedTask;
    }

    Task<IReadOnlyList<Category>> ICategoryRepository.ListAsync(CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<Category>>(Categories.ToArray());

    Task<Category?> ICategoryRepository.GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        Task.FromResult(Categories.FirstOrDefault(category => category.Id == id));

    Task ICategoryRepository.AddAsync(Category category, CancellationToken cancellationToken)
    {
        Categories.Add(category);
        return Task.CompletedTask;
    }

    Task<IReadOnlyList<Transaction>> ITransactionRepository.ListAsync(CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<Transaction>>(Transactions.ToArray());

    Task<IReadOnlyList<Transaction>> ITransactionRepository.GetByIdsAsync(
        IReadOnlyCollection<Guid> ids,
        CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<Transaction>>(Transactions.Where(transaction => ids.Contains(transaction.Id)).ToArray());

    Task ITransactionRepository.AddAsync(Transaction transaction, CancellationToken cancellationToken)
    {
        Transactions.Add(transaction);
        return Task.CompletedTask;
    }

    Task ITransactionRepository.AddRangeAsync(IReadOnlyCollection<Transaction> transactions, CancellationToken cancellationToken)
    {
        Transactions.AddRange(transactions);
        return Task.CompletedTask;
    }

    Task<IReadOnlyList<ImportBatch>> IImportBatchRepository.ListAsync(CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<ImportBatch>>(ImportBatches.ToArray());

    Task<bool> IImportBatchRepository.ExistsBySourceHashAsync(
        Guid ledgerId,
        string sourceSha256,
        CancellationToken cancellationToken) =>
        Task.FromResult(ImportBatches.Any(batch => batch.LedgerId == ledgerId && batch.SourceSha256 == sourceSha256));

    Task IImportBatchRepository.AddAsync(ImportBatch batch, CancellationToken cancellationToken)
    {
        ImportBatches.Add(batch);
        return Task.CompletedTask;
    }

    Task<IReadOnlyList<RecurringPlan>> IRecurringPlanRepository.ListAsync(CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<RecurringPlan>>(RecurringPlans.ToArray());

    Task<RecurringPlan?> IRecurringPlanRepository.GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        Task.FromResult(RecurringPlans.FirstOrDefault(plan => plan.Id == id));

    Task IRecurringPlanRepository.AddAsync(RecurringPlan plan, CancellationToken cancellationToken)
    {
        RecurringPlans.Add(plan);
        return Task.CompletedTask;
    }

    Task<IReadOnlyList<CategorizationRule>> ICategorizationRuleRepository.ListAsync(CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<CategorizationRule>>(Rules.ToArray());

    Task<CategorizationRule?> ICategorizationRuleRepository.GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        Task.FromResult(Rules.FirstOrDefault(rule => rule.Id == id));

    Task ICategorizationRuleRepository.AddAsync(CategorizationRule rule, CancellationToken cancellationToken)
    {
        Rules.Add(rule);
        return Task.CompletedTask;
    }

    Task<IReadOnlyList<RuleMatchMetric>> IRuleMatchMetricRepository.ListAsync(CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<RuleMatchMetric>>(RuleMatchMetrics.ToArray());

    Task<RuleMatchMetric?> IRuleMatchMetricRepository.GetAsync(
        Guid ruleId,
        string period,
        CancellationToken cancellationToken) =>
        Task.FromResult(RuleMatchMetrics.FirstOrDefault(metric => metric.RuleId == ruleId && metric.Period == period));

    Task IRuleMatchMetricRepository.AddAsync(RuleMatchMetric metric, CancellationToken cancellationToken)
    {
        RuleMatchMetrics.Add(metric);
        return Task.CompletedTask;
    }

    Task<IReadOnlyList<Investment>> IInvestmentRepository.ListAsync(CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<Investment>>(Investments.ToArray());

    Task<Investment?> IInvestmentRepository.GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        Task.FromResult(Investments.FirstOrDefault(investment => investment.Id == id));

    Task IInvestmentRepository.AddAsync(Investment investment, CancellationToken cancellationToken)
    {
        Investments.Add(investment);
        return Task.CompletedTask;
    }

    Task<IReadOnlyList<InvestmentValuation>> IInvestmentValuationRepository.ListAsync(CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<InvestmentValuation>>(InvestmentValuations.ToArray());

    Task IInvestmentValuationRepository.AddAsync(InvestmentValuation valuation, CancellationToken cancellationToken)
    {
        InvestmentValuations.Add(valuation);
        return Task.CompletedTask;
    }

    Task IUnitOfWork.SaveChangesAsync(CancellationToken cancellationToken)
    {
        SaveCount++;
        return Task.CompletedTask;
    }

    private void RemoveLedger(Ledger ledger)
    {
        Ledgers.Remove(ledger);
        Accounts.RemoveAll(account => account.LedgerId == ledger.Id);
        Institutions.RemoveAll(institution => institution.LedgerId == ledger.Id);
        Categories.RemoveAll(category => category.LedgerId == ledger.Id);
        Transactions.RemoveAll(transaction => transaction.LedgerId == ledger.Id);
        Members.RemoveAll(member => member.LedgerId == ledger.Id);
        Shares.RemoveAll(share => share.LedgerId == ledger.Id);
        RecurringPlans.RemoveAll(plan => plan.LedgerId == ledger.Id);
        RuleMatchMetrics.RemoveAll(metric => metric.LedgerId == ledger.Id);
        Rules.RemoveAll(rule => rule.LedgerId == ledger.Id);
        var investmentIds = Investments.Where(investment => investment.LedgerId == ledger.Id).Select(investment => investment.Id).ToHashSet();
        InvestmentValuations.RemoveAll(valuation => investmentIds.Contains(valuation.InvestmentId));
        Investments.RemoveAll(investment => investment.LedgerId == ledger.Id);
    }
}
