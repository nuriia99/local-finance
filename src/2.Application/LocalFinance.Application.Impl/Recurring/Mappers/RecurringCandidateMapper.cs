using LocalFinance.Application.Contracts.Recurring;
using LocalFinance.Domain.Accounts;
using LocalFinance.Domain.Ledgers;
using LocalFinance.Domain.Recurring;

namespace LocalFinance.Application.Impl.Recurring.Mappers;

internal static class RecurringCandidateMapper
{
    public static RecurringCandidateDto Map(
        RecurringCandidate candidate,
        IReadOnlyDictionary<Guid, Ledger> ledgers,
        IReadOnlyDictionary<Guid, Account> accounts) =>
        new(
            candidate.LedgerId,
            ledgers.GetValueOrDefault(candidate.LedgerId)?.Name ?? "Desconocido",
            candidate.AccountId,
            accounts.GetValueOrDefault(candidate.AccountId)?.Name ?? "Desconocido",
            candidate.Name,
            candidate.AmountCents,
            candidate.Cadence,
            candidate.DayOfMonth,
            candidate.NextDueDate,
            candidate.StartDate,
            candidate.Reason,
            candidate.Occurrences
                .Select(occurrence => new RecurringOccurrenceDto(
                    occurrence.TransactionId,
                    occurrence.Date,
                    occurrence.Description,
                    occurrence.AmountCents))
                .ToArray());
}
