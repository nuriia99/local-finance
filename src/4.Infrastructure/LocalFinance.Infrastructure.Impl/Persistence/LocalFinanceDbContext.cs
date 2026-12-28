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

using Microsoft.EntityFrameworkCore;

namespace LocalFinance.Infrastructure.Impl.Persistence;

public sealed class LocalFinanceDbContext(DbContextOptions<LocalFinanceDbContext> options) : DbContext(options)
{
    public DbSet<Profile> Profiles => Set<Profile>();

    public DbSet<Ledger> Ledgers => Set<Ledger>();

    public DbSet<JointMember> JointMembers => Set<JointMember>();

    public DbSet<JointShare> JointShares => Set<JointShare>();

    public DbSet<Institution> Institutions => Set<Institution>();

    public DbSet<Account> Accounts => Set<Account>();

    public DbSet<Category> Categories => Set<Category>();

    public DbSet<Transaction> Transactions => Set<Transaction>();

    public DbSet<ImportBatch> ImportBatches => Set<ImportBatch>();

    public DbSet<RecurringPlan> RecurringPlans => Set<RecurringPlan>();

    public DbSet<CategorizationRule> CategorizationRules => Set<CategorizationRule>();

    public DbSet<RuleMatchMetric> RuleMatchMetrics => Set<RuleMatchMetric>();

    public DbSet<Investment> Investments => Set<Investment>();

    public DbSet<InvestmentValuation> InvestmentValuations => Set<InvestmentValuation>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(LocalFinanceDbContext).Assembly);
    }
}
