using LocalFinance.Domain.Ledgers;

namespace LocalFinance.Domain.RepositoryContracts;

public interface IJointLedgerRepository
{
    Task<IReadOnlyList<JointMember>> ListAllMembersAsync(CancellationToken cancellationToken);

    Task<IReadOnlyList<JointShare>> ListAllSharesAsync(CancellationToken cancellationToken);

    Task<IReadOnlyList<JointMember>> ListMembersAsync(Guid ledgerId, CancellationToken cancellationToken);

    Task<IReadOnlyList<JointShare>> ListSharesAsync(Guid ledgerId, CancellationToken cancellationToken);

    Task<bool> IsMemberAsync(Guid ledgerId, Guid profileId, CancellationToken cancellationToken);

    Task<bool> HasAnyMembershipAsync(Guid profileId, CancellationToken cancellationToken);

    Task AddMembersAsync(IReadOnlyCollection<JointMember> members, CancellationToken cancellationToken);

    Task AddSharesAsync(IReadOnlyCollection<JointShare> shares, CancellationToken cancellationToken);
}
