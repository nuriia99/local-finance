using LocalFinance.Application.Contracts.Ledgers;

namespace LocalFinance.Presentation.WebApi.ViewModels;

public sealed class LedgerRowViewModel
{
    public required LedgerDto Ledger { get; init; }

    public IReadOnlyList<JointShareDto> Shares { get; init; } = [];
}
