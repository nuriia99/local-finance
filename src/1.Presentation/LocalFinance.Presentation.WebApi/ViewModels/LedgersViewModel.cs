using LocalFinance.Application.Contracts.Profiles;

namespace LocalFinance.Presentation.WebApi.ViewModels;

public sealed class LedgersViewModel
{
    public IReadOnlyList<LedgerRowViewModel> Ledgers { get; init; } = [];

    public IReadOnlyList<ProfileDto> RealProfiles { get; init; } = [];
}
