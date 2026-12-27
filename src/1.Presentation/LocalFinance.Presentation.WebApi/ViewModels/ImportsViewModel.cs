using LocalFinance.Application.Contracts.Finance;

namespace LocalFinance.Presentation.WebApi.ViewModels;

public sealed class ImportsViewModel
{
    public IReadOnlyList<AccountDto> Accounts { get; init; } = [];

    public IReadOnlyList<InstitutionDto> Institutions { get; init; } = [];
}
