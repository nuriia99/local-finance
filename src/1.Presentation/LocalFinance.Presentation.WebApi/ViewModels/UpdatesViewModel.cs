using LocalFinance.Application.Contracts.Imports;

namespace LocalFinance.Presentation.WebApi.ViewModels;

public sealed class UpdatesViewModel
{
    public required UpdateStatusDto Status { get; init; }
}
