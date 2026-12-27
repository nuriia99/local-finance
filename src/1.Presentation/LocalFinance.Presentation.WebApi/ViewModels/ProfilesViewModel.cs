using LocalFinance.Application.Contracts.Profiles;

namespace LocalFinance.Presentation.WebApi.ViewModels;

public sealed class ProfilesViewModel
{
    public IReadOnlyList<ProfileDto> Profiles { get; init; } = [];
}
