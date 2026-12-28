using FluentAssertions;

using LocalFinance.Domain.Recurring;
using LocalFinance.Domain.Rules;
using LocalFinance.Domain.Transactions;

using Xunit;

namespace LocalFinance.Domain.Tests;

public sealed class RecurringAndRulesTests
{
    private static readonly Guid LedgerId = Guid.NewGuid();
    private static readonly Guid AccountId = Guid.NewGuid();

    [Fact]
    public void Detector_should_find_same_concept_with_similar_amount()
    {
        var today = new DateOnly(2026, 12, 31);
        var transactions = new[]
        {
            Transaction.CreateExpense(LedgerId, AccountId, new DateOnly(2026, 10, 10), "Recibo gimnasio", 3000, null),
            Transaction.CreateExpense(LedgerId, AccountId, new DateOnly(2026, 11, 9), "Recibo gimnasio", 3100, null),
            Transaction.CreateExpense(LedgerId, AccountId, new DateOnly(2026, 12, 11), "Recibo gimnasio", 2950, null)
        };

        var candidates = RecurringCandidateDetector.Detect(transactions, [], today);

        var candidate = candidates.Should().ContainSingle().Subject;
        candidate.Name.Should().Be("Recibo gimnasio");
        candidate.AmountCents.Should().Be(3000);
        candidate.Occurrences.Should().HaveCount(3);
        candidate.DayOfMonth.Should().Be(10);
        candidate.NextDueDate.Should().Be(new DateOnly(2027, 1, 10));
    }

    [Fact]
    public void Detector_should_find_similar_concept_with_same_amount()
    {
        var today = new DateOnly(2026, 12, 31);
        var transactions = new[]
        {
            Transaction.CreateExpense(LedgerId, AccountId, new DateOnly(2026, 10, 5), "Netflix suscripcion enero", 1200, null),
            Transaction.CreateExpense(LedgerId, AccountId, new DateOnly(2026, 11, 5), "Netflix suscripcion febrero", 1200, null),
            Transaction.CreateExpense(LedgerId, AccountId, new DateOnly(2026, 12, 5), "Netflix suscripcion marzo", 1200, null)
        };

        var candidates = RecurringCandidateDetector.Detect(transactions, [], today);

        candidates.Should().ContainSingle(candidate => candidate.AmountCents == 1200 && candidate.Occurrences.Count == 3);
    }

    [Fact]
    public void Detector_should_reject_short_intervals_and_fewer_than_three_occurrences()
    {
        var today = new DateOnly(2026, 12, 31);
        var shortInterval = new[]
        {
            Transaction.CreateExpense(LedgerId, AccountId, new DateOnly(2026, 9, 1), "Recibo gimnasio", 3000, null),
            Transaction.CreateExpense(LedgerId, AccountId, new DateOnly(2026, 9, 20), "Recibo gimnasio", 3000, null),
            Transaction.CreateExpense(LedgerId, AccountId, new DateOnly(2026, 10, 10), "Recibo gimnasio", 3000, null)
        };
        var twoOccurrences = new[]
        {
            Transaction.CreateExpense(LedgerId, AccountId, new DateOnly(2026, 10, 1), "Recibo gimnasio", 3000, null),
            Transaction.CreateExpense(LedgerId, AccountId, new DateOnly(2026, 11, 1), "Recibo gimnasio", 3000, null)
        };

        RecurringCandidateDetector.Detect(shortInterval, [], today).Should().BeEmpty();
        RecurringCandidateDetector.Detect(twoOccurrences, [], today).Should().BeEmpty();
    }

    [Fact]
    public void Detector_should_exclude_transfers_and_transactions_matching_active_plans()
    {
        var today = new DateOnly(2026, 12, 31);
        var transfers = new[]
        {
            Transaction.CreateTransferLeg(LedgerId, AccountId, new DateOnly(2026, 10, 1), "Aportacion", -40000, Guid.NewGuid(), TransferKind.JointContribution),
            Transaction.CreateTransferLeg(LedgerId, AccountId, new DateOnly(2026, 11, 1), "Aportacion", -40000, Guid.NewGuid(), TransferKind.JointContribution),
            Transaction.CreateTransferLeg(LedgerId, AccountId, new DateOnly(2026, 12, 1), "Aportacion", -40000, Guid.NewGuid(), TransferKind.JointContribution)
        };
        var plan = RecurringPlan.Create(
            LedgerId,
            RecurringPlanKind.Expense,
            "Recibo gimnasio",
            3000,
            10,
            new DateOnly(2027, 1, 10),
            new DateOnly(2026, 10, 10),
            AccountId,
            null,
            null,
            false);
        var expenses = new[]
        {
            Transaction.CreateExpense(LedgerId, AccountId, new DateOnly(2026, 10, 10), "Recibo gimnasio", 3000, null),
            Transaction.CreateExpense(LedgerId, AccountId, new DateOnly(2026, 11, 10), "Recibo gimnasio", 3000, null),
            Transaction.CreateExpense(LedgerId, AccountId, new DateOnly(2026, 12, 10), "Recibo gimnasio", 3000, null)
        };

        RecurringCandidateDetector.Detect(transfers, [], today).Should().BeEmpty();
        RecurringCandidateDetector.Detect(expenses, [plan], today).Should().BeEmpty();
    }

    [Fact]
    public void Detector_should_keep_accounts_separate()
    {
        var today = new DateOnly(2026, 12, 31);
        var otherAccount = Guid.NewGuid();
        var transactions = new[]
        {
            Transaction.CreateExpense(LedgerId, AccountId, new DateOnly(2026, 10, 1), "Recibo gimnasio", 3000, null),
            Transaction.CreateExpense(LedgerId, otherAccount, new DateOnly(2026, 11, 1), "Recibo gimnasio", 3000, null),
            Transaction.CreateExpense(LedgerId, AccountId, new DateOnly(2026, 12, 1), "Recibo gimnasio", 3000, null)
        };

        RecurringCandidateDetector.Detect(transactions, [], today).Should().BeEmpty();
    }

    [Fact]
    public void Categorization_rule_should_match_ignoring_case_and_accents_and_respect_priority()
    {
        var categoryA = Guid.NewGuid();
        var categoryB = Guid.NewGuid();
        var first = CategorizationRule.Create(LedgerId, "Netflix", "NETFLIX", categoryA, 1);
        var second = CategorizationRule.Create(LedgerId, "Suscripcion", "suscripción", categoryB, 2);

        first.Matches("Cargo netflix mensual").Should().BeTrue();
        second.Matches("Suscripcion digital").Should().BeTrue();
        second.Matches("Compra supermercado").Should().BeFalse();

        var matched = CategorizationRuleMatcher.FindMatch([second, first], "Suscripcion netflix");
        matched.Should().BeSameAs(first);

        first.RecordMatch();
        first.RecordManualOverride();
        first.MatchCount.Should().Be(1);
        first.ManualOverrideCount.Should().Be(1);
    }

    [Fact]
    public void Rule_match_metric_should_format_monthly_period()
    {
        RuleMatchMetric.PeriodFor(new DateOnly(2026, 2, 15)).Should().Be("2026-02");

        var metric = RuleMatchMetric.Create(LedgerId, Guid.NewGuid(), "2026-02");
        metric.IncrementMatched();
        metric.IncrementMatched();
        metric.IncrementManualOverrides();

        metric.Matched.Should().Be(2);
        metric.ManualOverrides.Should().Be(1);
    }
}
