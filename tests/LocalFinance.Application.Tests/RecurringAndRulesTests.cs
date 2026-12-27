using FluentAssertions;

using LocalFinance.Application.Contracts.Recurring;
using LocalFinance.Application.Impl.Finance;
using LocalFinance.Application.Impl.Recurring;
using LocalFinance.Application.Impl.Rules;
using LocalFinance.Domain.Accounts;
using LocalFinance.Domain.Categories;
using LocalFinance.Domain.Ledgers;
using LocalFinance.Domain.Profiles;
using LocalFinance.Domain.Recurring;
using LocalFinance.Domain.Rules;
using LocalFinance.Domain.Transactions;

using Xunit;

namespace LocalFinance.Application.Tests;

public sealed class RecurringAndRulesTests
{
    private static readonly DateOnly Today = new(2026, 12, 27);

    [Fact]
    public async Task Recurring_plan_should_be_created_and_reconciled_with_real_transaction()
    {
        var store = BuildStore(out var personalLedger, out var personalAccount, out _, out _);
        store.Transactions.Add(Transaction.CreateExpense(
            personalLedger.Id,
            personalAccount.Id,
            new DateOnly(2027, 1, 10),
            "Recibo gimnasio",
            3000,
            null));
        var service = BuildRecurringService(store);

        var create = await service.CreateAsync(
            new CreateRecurringPlanRequest(
                personalLedger.Id,
                RecurringPlanKind.Expense,
                "Recibo gimnasio",
                3000,
                10,
                new DateOnly(2026, 10, 10),
                new DateOnly(2027, 1, 10),
                personalAccount.Id,
                null,
                null,
                false),
            CancellationToken.None);
        var plans = await service.ListAsync(CancellationToken.None);

        create.IsSuccess.Should().BeTrue();
        store.RecurringPlans.Should().ContainSingle();
        plans.Should().ContainSingle(plan =>
            plan.IsReconciled
            && plan.MatchedDescription == "Recibo gimnasio"
            && plan.MatchedDate == new DateOnly(2027, 1, 10));
    }

    [Fact]
    public async Task Recurring_plan_should_reject_account_from_another_ledger_and_invalid_joint_contribution()
    {
        var store = BuildStore(out var personalLedger, out var personalAccount, out var jointLedger, out var jointAccount);
        var service = BuildRecurringService(store);

        var wrongAccount = await service.CreateAsync(
            new CreateRecurringPlanRequest(
                personalLedger.Id,
                RecurringPlanKind.Expense,
                "Gimnasio",
                3000,
                10,
                Today,
                Today,
                jointAccount.Id,
                null,
                null,
                false),
            CancellationToken.None);
        var wrongContribution = await service.CreateAsync(
            new CreateRecurringPlanRequest(
                personalLedger.Id,
                RecurringPlanKind.Expense,
                "Aportacion",
                40000,
                1,
                Today,
                Today,
                personalAccount.Id,
                null,
                null,
                true),
            CancellationToken.None);
        var jointContribution = await service.CreateAsync(
            new CreateRecurringPlanRequest(
                personalLedger.Id,
                RecurringPlanKind.Transfer,
                "Aportacion conjunta",
                40000,
                1,
                Today,
                Today.AddMonths(1),
                personalAccount.Id,
                jointAccount.Id,
                null,
                true),
            CancellationToken.None);

        wrongAccount.Error!.Code.Should().Be("recurring_account_invalid");
        wrongContribution.Error!.Code.Should().Be("recurring_joint_contribution_invalid");
        jointContribution.IsSuccess.Should().BeTrue();
        store.RecurringPlans.Should().ContainSingle(plan => plan.IsJointContribution);
    }

    [Fact]
    public async Task Recurring_service_should_map_detected_candidates_with_names()
    {
        var store = BuildStore(out var personalLedger, out var personalAccount, out _, out _);
        store.Transactions.AddRange([
            Transaction.CreateExpense(personalLedger.Id, personalAccount.Id, new DateOnly(2026, 10, 10), "Recibo gimnasio", 3000, null),
            Transaction.CreateExpense(personalLedger.Id, personalAccount.Id, new DateOnly(2026, 11, 9), "Recibo gimnasio", 3100, null),
            Transaction.CreateExpense(personalLedger.Id, personalAccount.Id, new DateOnly(2026, 12, 11), "Recibo gimnasio", 2950, null)
        ]);
        var service = BuildRecurringService(store);

        var candidates = await service.DetectCandidatesAsync(Today, CancellationToken.None);

        var candidate = candidates.Should().ContainSingle().Subject;
        candidate.LedgerName.Should().Be(personalLedger.Name);
        candidate.AccountName.Should().Be(personalAccount.Name);
        candidate.Occurrences.Should().HaveCount(3);
    }

    [Fact]
    public async Task Applying_rules_should_categorize_only_uncategorized_normal_transactions()
    {
        var store = BuildStore(out var personalLedger, out var personalAccount, out _, out _);
        var category = Category.Create(personalLedger.Id, "Ocio");
        store.Categories.Add(category);
        var uncategorized = Transaction.CreateExpense(personalLedger.Id, personalAccount.Id, Today, "Cargo Netflix", 1200, null);
        var alreadyCategorized = Transaction.CreateExpense(personalLedger.Id, personalAccount.Id, Today, "Cargo Netflix antiguo", 1200, category.Id);
        var otherLedger = Transaction.CreateExpense(Guid.NewGuid(), Guid.NewGuid(), Today, "Cargo Netflix", 1200, null);
        store.Transactions.AddRange([uncategorized, alreadyCategorized, otherLedger]);
        var service = BuildRuleService(store);
        await service.CreateAsync(personalLedger.Id, "Netflix", "netflix", category.Id, 1, CancellationToken.None);

        var applied = await service.ApplyRulesAsync(personalLedger.Id, CancellationToken.None);

        applied.Value.Should().Be(1);
        uncategorized.CategoryId.Should().Be(category.Id);
        uncategorized.CategorySource.Should().Be(CategorySource.Rule);
        uncategorized.AppliedRuleId.Should().NotBeNull();
        alreadyCategorized.CategorySource.Should().Be(CategorySource.Manual);
        otherLedger.CategoryId.Should().BeNull();
        var rule = store.Rules.Should().ContainSingle().Subject;
        rule.MatchCount.Should().Be(1);
        store.RuleMatchMetrics.Should().ContainSingle(metric => metric.RuleId == rule.Id && metric.Matched == 1);
    }

    [Fact]
    public async Task Manual_override_should_update_rule_accuracy_metric()
    {
        var store = BuildStore(out var personalLedger, out var personalAccount, out _, out _);
        var ruleCategory = Category.Create(personalLedger.Id, "Ocio");
        var manualCategory = Category.Create(personalLedger.Id, "Otros");
        store.Categories.AddRange([ruleCategory, manualCategory]);
        var transaction = Transaction.CreateExpense(personalLedger.Id, personalAccount.Id, Today, "Cargo Netflix", 1200, null);
        store.Transactions.Add(transaction);
        var ruleService = BuildRuleService(store);
        var created = await ruleService.CreateAsync(personalLedger.Id, "Netflix", "netflix", ruleCategory.Id, 0, CancellationToken.None);
        await ruleService.ApplyRulesAsync(personalLedger.Id, CancellationToken.None);
        var overrideService = new TransactionCategoryService(
            store,
            store,
            store,
            new RuleMatchRecorder(store),
            store);

        var overrideResult = await overrideService.AssignCategoryAsync(transaction.Id, manualCategory.Id, CancellationToken.None);
        var rules = await ruleService.ListAsync(CancellationToken.None);

        overrideResult.IsSuccess.Should().BeTrue();
        transaction.CategoryId.Should().Be(manualCategory.Id);
        transaction.CategorySource.Should().Be(CategorySource.Manual);
        transaction.AppliedRuleId.Should().BeNull();
        var rule = rules.Should().ContainSingle(item => item.Id == created.Value!.Id).Subject;
        rule.MatchCount.Should().Be(1);
        rule.ManualOverrideCount.Should().Be(1);
        rule.AccuracyPercent.Should().Be(50);
        store.RuleMatchMetrics.Should().ContainSingle(metric => metric.Matched == 1 && metric.ManualOverrides == 1);
    }

    [Fact]
    public async Task Transaction_service_should_auto_apply_rule_when_no_category_is_chosen()
    {
        var store = BuildStore(out var personalLedger, out var personalAccount, out _, out _);
        var category = Category.Create(personalLedger.Id, "Ocio");
        store.Categories.Add(category);
        store.Rules.Add(CategorizationRule.Create(personalLedger.Id, "Netflix", "netflix", category.Id, 0));
        var service = new TransactionService(
            store,
            store,
            store,
            store,
            store,
            new CategorizationRuleApplier(new RuleMatchRecorder(store)),
            new TransferValidator(store, store, store));

        var result = await service.AddExpenseAsync(personalAccount.Id, null, Today, "Cargo Netflix", 1200, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value!.CategoryId.Should().Be(category.Id);
        store.Rules[0].MatchCount.Should().Be(1);
    }

    [Fact]
    public async Task Rule_service_should_reject_category_from_another_ledger()
    {
        var store = BuildStore(out var personalLedger, out _, out var jointLedger, out _);
        var jointCategory = Category.Create(jointLedger.Id, "Conjunta");
        store.Categories.Add(jointCategory);
        var service = BuildRuleService(store);

        var result = await service.CreateAsync(personalLedger.Id, "Regla", "texto", jointCategory.Id, 0, CancellationToken.None);

        result.Error!.Code.Should().Be("category_not_found");
    }

    [Fact]
    public async Task Transaction_service_should_keep_manual_category_instead_of_rule()
    {
        var store = BuildStore(out var personalLedger, out var personalAccount, out _, out _);
        var ruleCategory = Category.Create(personalLedger.Id, "Ocio");
        var manualCategory = Category.Create(personalLedger.Id, "Otros");
        store.Categories.AddRange([ruleCategory, manualCategory]);
        store.Rules.Add(CategorizationRule.Create(personalLedger.Id, "Netflix", "netflix", ruleCategory.Id, 0));
        var service = new TransactionService(
            store,
            store,
            store,
            store,
            store,
            new CategorizationRuleApplier(new RuleMatchRecorder(store)),
            new TransferValidator(store, store, store));

        var result = await service.AddExpenseAsync(personalAccount.Id, manualCategory.Id, Today, "Cargo Netflix", 1200, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value!.CategoryId.Should().Be(manualCategory.Id);
        store.Rules[0].MatchCount.Should().Be(0);
        store.RuleMatchMetrics.Should().BeEmpty();
    }

    private static RecurringPlanService BuildRecurringService(FakeStore store) =>
        new(
            store,
            store,
            store,
            new RecurringPlanValidator(store, store, store, store),
            new RecurringCandidateService(store, store, store, store));

    private static CategorizationRuleService BuildRuleService(FakeStore store) =>
        new(
            store,
            store,
            store,
            store,
            store,
            new CategorizationRuleApplier(new RuleMatchRecorder(store)));

    private static FakeStore BuildStore(
        out Ledger personalLedger,
        out Account personalAccount,
        out Ledger jointLedger,
        out Account jointAccount)
    {
        var store = new FakeStore();
        var member = Profile.CreateReal("Uno");
        var partner = Profile.CreateReal("Dos");
        personalLedger = Ledger.CreatePersonal(member.Id);
        jointLedger = Ledger.CreateJoint("Piso");
        personalAccount = Account.Create(personalLedger.Id, null, "Cuenta personal", AccountType.Checking, 100000);
        jointAccount = Account.Create(jointLedger.Id, null, "Cuenta conjunta", AccountType.Checking, 0);
        store.Profiles.AddRange([member, partner]);
        store.Ledgers.AddRange([personalLedger, jointLedger]);
        store.Accounts.AddRange([personalAccount, jointAccount]);
        store.Members.AddRange([
            new JointMember(jointLedger.Id, member.Id, DateTimeOffset.UtcNow),
            new JointMember(jointLedger.Id, partner.Id, DateTimeOffset.UtcNow)
        ]);
        store.Shares.AddRange([
            new JointShare(Guid.NewGuid(), jointLedger.Id, member.Id, 5000, Today, DateTimeOffset.UtcNow),
            new JointShare(Guid.NewGuid(), jointLedger.Id, partner.Id, 5000, Today, DateTimeOffset.UtcNow)
        ]);
        return store;
    }
}
