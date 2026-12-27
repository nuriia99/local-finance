using LocalFinance.XCutting;

namespace LocalFinance.Application.Contracts.Profiles;

public interface IProfileService
{
    Task<IReadOnlyList<ProfileDto>> ListAsync(CancellationToken cancellationToken);

    Task<OperationResult<ProfileDto>> CreateAsync(string name, CancellationToken cancellationToken);

    Task<OperationResult> DeleteAsync(Guid profileId, CancellationToken cancellationToken);

    Task<OperationResult> ResetDemoAsync(CancellationToken cancellationToken);
}
