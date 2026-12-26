using LocalFinance.Domain.Ledgers;

namespace LocalFinance.Domain.RepositoryContracts;

public interface ILedgerRepository
{
    Task<IReadOnlyList<Ledger>> ListAsync(CancellationToken cancellationToken);

    Task<Ledger?> GetByIdAsync(Guid id, CancellationToken cancellationToken);

    Task<IReadOnlyList<Ledger>> ListByOwnerProfileAsync(Guid profileId, CancellationToken cancellationToken);

    Task<IReadOnlyList<JointMember>> ListJointMembersAsync(Guid ledgerId, CancellationToken cancellationToken);

    Task<bool> IsJointMemberAsync(Guid ledgerId, Guid profileId, CancellationToken cancellationToken);

    Task<bool> HasAnyJointMembershipAsync(Guid profileId, CancellationToken cancellationToken);

    Task<IReadOnlyList<JointShare>> ListJointSharesAsync(Guid ledgerId, CancellationToken cancellationToken);

    Task AddAsync(Ledger ledger, CancellationToken cancellationToken);

    Task AddJointMembersAsync(IReadOnlyCollection<JointMember> members, CancellationToken cancellationToken);

    Task AddJointSharesAsync(IReadOnlyCollection<JointShare> shares, CancellationToken cancellationToken);

    void Remove(Ledger ledger);
}
