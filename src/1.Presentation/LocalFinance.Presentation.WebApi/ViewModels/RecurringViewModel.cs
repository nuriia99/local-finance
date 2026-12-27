using LocalFinance.Application.Contracts.Finance;
using LocalFinance.Application.Contracts.Ledgers;
using LocalFinance.Application.Contracts.Recurring;

namespace LocalFinance.Presentation.WebApi.ViewModels;

public sealed class RecurringViewModel
{
    public IReadOnlyList<RecurringPlanDto> Plans { get; init; } = [];

    public IReadOnlyList<RecurringCandidateDto> Candidates { get; init; } = [];

    public IReadOnlyList<LedgerDto> Ledgers { get; init; } = [];

    public IReadOnlyList<AccountDto> Accounts { get; init; } = [];

    public IReadOnlyList<CategoryDto> Categories { get; init; } = [];
}
