using LocalFinance.Domain.Text;
using LocalFinance.Domain.Transactions;

namespace LocalFinance.Domain.Recurring;

public sealed record RecurringOccurrence(
    Guid TransactionId,
    DateOnly Date,
    string Description,
    long AmountCents);

public sealed record RecurringCandidate(
    Guid LedgerId,
    Guid AccountId,
    string Name,
    long AmountCents,
    RecurringCadence Cadence,
    int DayOfMonth,
    DateOnly NextDueDate,
    DateOnly StartDate,
    string Reason,
    IReadOnlyList<RecurringOccurrence> Occurrences);

public static class RecurringMatchingPolicy
{
    public static bool TransactionMatchesPlan(RecurringPlan plan, Transaction transaction)
    {
        if (transaction.LedgerId != plan.LedgerId || transaction.AccountId != plan.FromAccountId)
        {
            return false;
        }

        var expectedSign = plan.Kind == RecurringPlanKind.Income ? 1 : -1;
        var expectedKind = plan.Kind == RecurringPlanKind.Transfer ? TransactionKind.Transfer : TransactionKind.Normal;
        if (transaction.Kind != expectedKind || Math.Sign(transaction.AmountCents) != expectedSign)
        {
            return false;
        }

        return MatchesPair(
            plan.Name,
            plan.AmountCents,
            transaction.Description,
            Math.Abs(transaction.AmountCents));
    }

    public static bool MatchesPair(
        string firstDescription,
        long firstAmountCents,
        string secondDescription,
        long secondAmountCents)
    {
        var firstAmount = Math.Abs(firstAmountCents);
        var secondAmount = Math.Abs(secondAmountCents);
        var sameConcept = string.Equals(
            TextNormalization.Normalize(firstDescription),
            TextNormalization.Normalize(secondDescription),
            StringComparison.Ordinal);
        var similarConcept = sameConcept
            || TextNormalization.AreDescriptionsSimilar(firstDescription, secondDescription);
        var sameAmount = firstAmount == secondAmount;
        var similarAmount = IsWithinTenPercent(firstAmount, secondAmount);
        return (sameConcept && similarAmount) || (similarConcept && sameAmount);
    }

    public static bool IsWithinTenPercent(long firstAmount, long secondAmount)
    {
        var first = Math.Abs(firstAmount);
        var second = Math.Abs(secondAmount);
        var reference = Math.Max(first, second);
        if (reference == 0)
        {
            return true;
        }

        return Math.Abs(first - second) * 10 <= reference;
    }

    public static DateOnly NextMonthlyDate(DateOnly reference, int dayOfMonth)
    {
        var nextMonth = new DateOnly(reference.Year, reference.Month, 1).AddMonths(1);
        var day = Math.Min(dayOfMonth, DateTime.DaysInMonth(nextMonth.Year, nextMonth.Month));
        return new DateOnly(nextMonth.Year, nextMonth.Month, day);
    }

    public static long Median(IReadOnlyCollection<long> values)
    {
        if (values.Count == 0)
        {
            return 0;
        }

        var ordered = values.Order().ToArray();
        var middle = ordered.Length / 2;
        return ordered.Length % 2 == 1
            ? ordered[middle]
            : (ordered[middle - 1] + ordered[middle]) / 2;
    }
}
