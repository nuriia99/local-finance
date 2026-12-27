using LocalFinance.Domain.Text;
using LocalFinance.Domain.Transactions;

namespace LocalFinance.Domain.Recurring;

public static class RecurringCandidateDetector
{
    private const int MinimumOccurrences = 3;
    private const int MinimumGapDays = 25;
    private const int MaximumGapDays = 35;

    public static IReadOnlyList<RecurringCandidate> Detect(
        IReadOnlyList<Transaction> transactions,
        IReadOnlyList<RecurringPlan> activePlans,
        DateOnly today)
    {
        var active = activePlans.Where(plan => plan.IsActive).ToArray();
        var eligible = transactions
            .Where(transaction => transaction.Kind == TransactionKind.Normal
                && transaction.AmountCents < 0
                && transaction.Date <= today
                && !active.Any(plan => RecurringMatchingPolicy.TransactionMatchesPlan(plan, transaction)))
            .ToArray();

        var candidates = new List<RecurringCandidate>();
        foreach (var group in eligible.GroupBy(transaction => new { transaction.LedgerId, transaction.AccountId }))
        {
            candidates.AddRange(DetectInAccount(group.Key.LedgerId, group.Key.AccountId, group));
        }

        return candidates
            .OrderByDescending(candidate => candidate.AmountCents)
            .ThenBy(candidate => candidate.Name, StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }

    private static IEnumerable<RecurringCandidate> DetectInAccount(
        Guid ledgerId,
        Guid accountId,
        IEnumerable<Transaction> transactions)
    {
        var ordered = transactions
            .OrderBy(transaction => transaction.Date)
            .ThenBy(transaction => transaction.Id)
            .ToArray();
        var used = new HashSet<Guid>();

        for (var index = 0; index < ordered.Length; index++)
        {
            var seed = ordered[index];
            if (used.Contains(seed.Id))
            {
                continue;
            }

            var occurrences = new List<Transaction> { seed };
            var nextSearchIndex = index + 1;
            while (true)
            {
                var last = occurrences[^1];
                var matchIndex = FindNextOccurrenceIndex(ordered, nextSearchIndex, last, seed, occurrences);
                if (matchIndex < 0)
                {
                    break;
                }

                occurrences.Add(ordered[matchIndex]);
                nextSearchIndex = matchIndex + 1;
            }

            if (occurrences.Count < MinimumOccurrences)
            {
                continue;
            }

            foreach (var occurrence in occurrences)
            {
                used.Add(occurrence.Id);
            }

            var amounts = occurrences.Select(transaction => Math.Abs(transaction.AmountCents)).ToArray();
            var medianAmount = RecurringMatchingPolicy.Median(amounts);
            var dayOfMonth = ResolveMedianDay(occurrences);
            var lastOccurrence = occurrences[^1];
            yield return new RecurringCandidate(
                ledgerId,
                accountId,
                seed.Description,
                medianAmount,
                RecurringCadence.Monthly,
                dayOfMonth,
                RecurringMatchingPolicy.NextMonthlyDate(lastOccurrence.Date, dayOfMonth),
                occurrences[0].Date,
                $"Detectado en {occurrences.Count} movimientos con intervalo mensual.",
                occurrences
                    .Select(transaction => new RecurringOccurrence(
                        transaction.Id,
                        transaction.Date,
                        transaction.Description,
                        transaction.AmountCents))
                    .ToArray());
        }
    }

    private static int FindNextOccurrenceIndex(
        IReadOnlyList<Transaction> ordered,
        int startIndex,
        Transaction last,
        Transaction seed,
        IReadOnlyCollection<Transaction> group)
    {
        for (var index = startIndex; index < ordered.Count; index++)
        {
            var candidate = ordered[index];
            var gap = candidate.Date.DayNumber - last.Date.DayNumber;
            if (gap > MaximumGapDays)
            {
                break;
            }

            if (gap < MinimumGapDays || !MatchesGroup(candidate, seed, group))
            {
                continue;
            }

            return index;
        }

        return -1;
    }

    private static bool MatchesGroup(
        Transaction candidate,
        Transaction seed,
        IReadOnlyCollection<Transaction> group)
    {
        var candidateAmount = Math.Abs(candidate.AmountCents);
        var seedAmount = Math.Abs(seed.AmountCents);
        var amountsAfter = group.Select(transaction => Math.Abs(transaction.AmountCents)).Append(candidateAmount).ToArray();
        var medianAmount = RecurringMatchingPolicy.Median(amountsAfter);

        var sameConcept = string.Equals(
            TextNormalization.Normalize(seed.Description),
            TextNormalization.Normalize(candidate.Description),
            StringComparison.Ordinal);
        var similarConcept = sameConcept
            || TextNormalization.AreDescriptionsSimilar(seed.Description, candidate.Description);
        var similarAmountToMedian = IsCloseToReference(candidateAmount, medianAmount);
        var sameAmountAsSeed = candidateAmount == seedAmount;
        return (sameConcept && similarAmountToMedian) || (similarConcept && sameAmountAsSeed);
    }

    private static bool IsCloseToReference(long amount, long reference) =>
        reference > 0 && Math.Abs(amount - reference) * 10 <= reference;

    private static int ResolveMedianDay(IReadOnlyCollection<Transaction> occurrences)
    {
        var days = occurrences.Select(transaction => transaction.Date.Day).Order().ToArray();
        var middle = days.Length / 2;
        var median = days.Length % 2 == 1 ? days[middle] : (days[middle - 1] + days[middle]) / 2;
        return Math.Clamp(median, 1, 31);
    }
}
