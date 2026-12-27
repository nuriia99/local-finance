using LocalFinance.Application.Contracts.Finance;
using LocalFinance.Application.Contracts.Ledgers;

namespace LocalFinance.Presentation.WebApi.ViewModels;

public sealed class AccountsViewModel
{
    public IReadOnlyList<AccountRowViewModel> Accounts { get; init; } = [];

    public IReadOnlyList<LedgerDto> Ledgers { get; init; } = [];

    public IReadOnlyList<InstitutionDto> Institutions { get; init; } = [];
}
