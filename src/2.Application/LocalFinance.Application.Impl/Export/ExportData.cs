using LocalFinance.Domain.Accounts;
using LocalFinance.Domain.Categories;
using LocalFinance.Domain.Imports;
using LocalFinance.Domain.Institutions;
using LocalFinance.Domain.Investments;
using LocalFinance.Domain.Ledgers;
using LocalFinance.Domain.Profiles;
using LocalFinance.Domain.Recurring;
using LocalFinance.Domain.Rules;
using LocalFinance.Domain.Transactions;

namespace LocalFinance.Application.Impl.Export;

public sealed record ExportData
{
    public IReadOnlyList<Profile> Profiles { get; init; } = [];

    public IReadOnlyList<Ledger> Ledgers { get; init; } = [];

    public IReadOnlyList<JointMember> JointMembers { get; init; } = [];

    public IReadOnlyList<JointShare> JointShares { get; init; } = [];

    public IReadOnlyList<Institution> Institutions { get; init; } = [];

    public IReadOnlyList<Account> Accounts { get; init; } = [];

    public IReadOnlyList<Category> Categories { get; init; } = [];

    public IReadOnlyList<Transaction> Transactions { get; init; } = [];

    public IReadOnlyList<ImportBatch> ImportBatches { get; init; } = [];

    public IReadOnlyList<RecurringPlan> RecurringPlans { get; init; } = [];

    public IReadOnlyList<CategorizationRule> CategorizationRules { get; init; } = [];

    public IReadOnlyList<RuleMatchMetric> RuleMatchMetrics { get; init; } = [];

    public IReadOnlyList<Investment> Investments { get; init; } = [];

    public IReadOnlyList<InvestmentValuation> InvestmentValuations { get; init; } = [];
}
