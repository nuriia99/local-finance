using LocalFinance.Application.Contracts.Finance;
using LocalFinance.Application.Contracts.Ledgers;

namespace LocalFinance.Presentation.WebApi.ViewModels;

public sealed class TransactionsViewModel
{
    public IReadOnlyList<TransactionRowViewModel> Transactions { get; init; } = [];

    public IReadOnlyList<AccountDto> Accounts { get; init; } = [];

    public IReadOnlyList<CategoryDto> Categories { get; init; } = [];

    public IReadOnlyList<LedgerDto> Ledgers { get; init; } = [];
}
