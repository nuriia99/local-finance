using LocalFinance.Domain.Profiles;
using LocalFinance.XCutting;

namespace LocalFinance.Application.Contracts.Profiles;

public sealed record ProfileDto(Guid Id, string Name, ProfileKind Kind);

public interface IProfileService
{
    Task<IReadOnlyList<ProfileDto>> ListAsync(CancellationToken cancellationToken);

    Task<OperationResult<ProfileDto>> CreateAsync(string name, CancellationToken cancellationToken);

    Task<OperationResult> DeleteAsync(Guid profileId, CancellationToken cancellationToken);

    Task<OperationResult> ResetDemoAsync(CancellationToken cancellationToken);
}
