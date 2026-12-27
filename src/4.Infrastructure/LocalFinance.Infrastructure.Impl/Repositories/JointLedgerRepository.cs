using LocalFinance.Domain.Ledgers;
using LocalFinance.Domain.RepositoryContracts;
using LocalFinance.Infrastructure.Impl.Persistence;

using Microsoft.EntityFrameworkCore;

namespace LocalFinance.Infrastructure.Impl.Repositories;

public sealed class JointLedgerRepository(LocalFinanceDbContext dbContext) : IJointLedgerRepository
{
    public async Task<IReadOnlyList<JointMember>> ListAllMembersAsync(CancellationToken cancellationToken) =>
        await dbContext.JointMembers.AsNoTracking().ToArrayAsync(cancellationToken);

    public async Task<IReadOnlyList<JointShare>> ListAllSharesAsync(CancellationToken cancellationToken) =>
        await dbContext.JointShares.AsNoTracking().ToArrayAsync(cancellationToken);

    public async Task<IReadOnlyList<JointMember>> ListMembersAsync(
        Guid ledgerId,
        CancellationToken cancellationToken) =>
        await dbContext.JointMembers
            .Where(member => member.LedgerId == ledgerId)
            .AsNoTracking()
            .ToArrayAsync(cancellationToken);

    public async Task<IReadOnlyList<JointShare>> ListSharesAsync(
        Guid ledgerId,
        CancellationToken cancellationToken) =>
        await dbContext.JointShares
            .Where(share => share.LedgerId == ledgerId)
            .AsNoTracking()
            .ToArrayAsync(cancellationToken);

    public Task<bool> IsMemberAsync(Guid ledgerId, Guid profileId, CancellationToken cancellationToken) =>
        dbContext.JointMembers.AnyAsync(
            member => member.LedgerId == ledgerId && member.ProfileId == profileId,
            cancellationToken);

    public Task<bool> HasAnyMembershipAsync(Guid profileId, CancellationToken cancellationToken) =>
        dbContext.JointMembers.AnyAsync(member => member.ProfileId == profileId, cancellationToken);

    public async Task AddMembersAsync(
        IReadOnlyCollection<JointMember> members,
        CancellationToken cancellationToken) =>
        await dbContext.JointMembers.AddRangeAsync(members, cancellationToken);

    public async Task AddSharesAsync(
        IReadOnlyCollection<JointShare> shares,
        CancellationToken cancellationToken) =>
        await dbContext.JointShares.AddRangeAsync(shares, cancellationToken);
}
