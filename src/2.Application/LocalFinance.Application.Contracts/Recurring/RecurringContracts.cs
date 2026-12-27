using LocalFinance.Domain.Recurring;
using LocalFinance.XCutting;

namespace LocalFinance.Application.Contracts.Recurring;

public sealed record RecurringOccurrenceDto(
    Guid TransactionId,
    DateOnly Date,
    string Description,
    long AmountCents);

public sealed record RecurringCandidateDto(
    Guid LedgerId,
    string LedgerName,
    Guid AccountId,
    string AccountName,
    string Name,
    long AmountCents,
    RecurringCadence Cadence,
    int DayOfMonth,
    DateOnly NextDueDate,
    DateOnly StartDate,
    string Reason,
    IReadOnlyList<RecurringOccurrenceDto> Occurrences);

public sealed record RecurringPlanDto(
    Guid Id,
    Guid LedgerId,
    RecurringPlanKind Kind,
    string Name,
    long AmountCents,
    RecurringCadence Cadence,
    int DayOfMonth,
    DateOnly NextDueDate,
    Guid? FromAccountId,
    Guid? ToAccountId,
    Guid? CategoryId,
    bool IsJointContribution,
    bool IsActive,
    DateOnly StartDate,
    DateOnly? EndDate,
    bool IsReconciled,
    Guid? MatchedTransactionId,
    DateOnly? MatchedDate,
    string? MatchedDescription,
    long? MatchedAmountCents);

public sealed record CreateRecurringPlanRequest(
    Guid LedgerId,
    RecurringPlanKind Kind,
    string Name,
    long AmountCents,
    int DayOfMonth,
    DateOnly StartDate,
    DateOnly NextDueDate,
    Guid? FromAccountId,
    Guid? ToAccountId,
    Guid? CategoryId,
    bool IsJointContribution);

public interface IRecurringPlanService
{
    Task<IReadOnlyList<RecurringPlanDto>> ListAsync(CancellationToken cancellationToken);

    Task<IReadOnlyList<RecurringCandidateDto>> DetectCandidatesAsync(DateOnly today, CancellationToken cancellationToken);

    Task<OperationResult<RecurringPlanDto>> CreateAsync(
        CreateRecurringPlanRequest request,
        CancellationToken cancellationToken);

    Task<OperationResult> SetActiveAsync(Guid planId, bool isActive, CancellationToken cancellationToken);
}
