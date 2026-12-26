using LocalFinance.Domain.Ledgers;
using LocalFinance.Domain.RepositoryContracts;
using LocalFinance.Infrastructure.Impl.Persistence;

using Microsoft.EntityFrameworkCore;

namespace LocalFinance.Infrastructure.Impl.Repositories;

public sealed class LedgerRepository(LocalFinanceDbContext dbContext) : ILedgerRepository
{
    public async Task<IReadOnlyList<Ledger>> ListAsync(CancellationToken cancellationToken) =>
        await dbContext.Ledgers.AsNoTracking().ToArrayAsync(cancellationToken);

    public Task<Ledger?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        dbContext.Ledgers.FirstOrDefaultAsync(ledger => ledger.Id == id, cancellationToken);

    public async Task<IReadOnlyList<Ledger>> ListByOwnerProfileAsync(
        Guid profileId,
        CancellationToken cancellationToken) =>
        await dbContext.Ledgers
            .Where(ledger => ledger.OwnerProfileId == profileId)
            .ToArrayAsync(cancellationToken);

    public async Task<IReadOnlyList<JointMember>> ListJointMembersAsync(
        Guid ledgerId,
        CancellationToken cancellationToken) =>
        await dbContext.JointMembers
            .Where(member => member.LedgerId == ledgerId)
            .AsNoTracking()
            .ToArrayAsync(cancellationToken);

    public Task<bool> IsJointMemberAsync(Guid ledgerId, Guid profileId, CancellationToken cancellationToken) =>
        dbContext.JointMembers.AnyAsync(
            member => member.LedgerId == ledgerId && member.ProfileId == profileId,
            cancellationToken);

    public Task<bool> HasAnyJointMembershipAsync(Guid profileId, CancellationToken cancellationToken) =>
        dbContext.JointMembers.AnyAsync(member => member.ProfileId == profileId, cancellationToken);

    public async Task<IReadOnlyList<JointShare>> ListJointSharesAsync(
        Guid ledgerId,
        CancellationToken cancellationToken) =>
        await dbContext.JointShares
            .Where(share => share.LedgerId == ledgerId)
            .AsNoTracking()
            .ToArrayAsync(cancellationToken);

    public async Task AddAsync(Ledger ledger, CancellationToken cancellationToken) =>
        await dbContext.Ledgers.AddAsync(ledger, cancellationToken);

    public async Task AddJointMembersAsync(
        IReadOnlyCollection<JointMember> members,
        CancellationToken cancellationToken) =>
        await dbContext.JointMembers.AddRangeAsync(members, cancellationToken);

    public async Task AddJointSharesAsync(
        IReadOnlyCollection<JointShare> shares,
        CancellationToken cancellationToken) =>
        await dbContext.JointShares.AddRangeAsync(shares, cancellationToken);

    public void Remove(Ledger ledger) => dbContext.Ledgers.Remove(ledger);
}
