using LocalFinance.Application.Contracts.Finance;

namespace LocalFinance.Presentation.WebApi.ViewModels;

public sealed class CategoryRowViewModel
{
    public required CategoryDto Category { get; init; }

    public string LedgerName { get; init; } = string.Empty;
}
