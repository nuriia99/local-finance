using LocalFinance.Application.Contracts.Finance;

namespace LocalFinance.Presentation.WebApi.ViewModels;

public sealed class AccountRowViewModel
{
    public required AccountDto Account { get; init; }

    public string LedgerName { get; init; } = string.Empty;

    public string? InstitutionName { get; init; }
}
