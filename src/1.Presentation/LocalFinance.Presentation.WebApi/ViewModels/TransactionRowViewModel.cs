using LocalFinance.Application.Contracts.Finance;

namespace LocalFinance.Presentation.WebApi.ViewModels;

public sealed class TransactionRowViewModel
{
    public required TransactionDto Transaction { get; init; }

    public string LedgerName { get; init; } = string.Empty;

    public string AccountName { get; init; } = string.Empty;

    public string? CategoryName { get; init; }
}
