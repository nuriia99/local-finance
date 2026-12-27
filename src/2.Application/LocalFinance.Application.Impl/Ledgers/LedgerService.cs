using LocalFinance.Application.Contracts.Ledgers;
using LocalFinance.Application.Impl.Ledgers.Mappers;
using LocalFinance.Domain.Categories;
using LocalFinance.Domain.Ledgers;
using LocalFinance.Domain.RepositoryContracts;
using LocalFinance.XCutting;

namespace LocalFinance.Application.Impl.Ledgers;

public sealed class LedgerService(
    ILedgerRepository ledgers,
    IJointLedgerRepository jointLedgers,
    IProfileRepository profiles,
    ICategoryRepository categories,
    IUnitOfWork unitOfWork,
    JointLedgerValidator validator) : ILedgerService
{
    public async Task<IReadOnlyList<LedgerDto>> ListAsync(CancellationToken cancellationToken)
    {
        var all = await ledgers.ListAsync(cancellationToken);
        var profileMap = (await profiles.ListAsync(cancellationToken)).ToDictionary(profile => profile.Id);

        return all
            .OrderBy(ledger => ledger.Kind == LedgerKind.Demo ? 2 : ledger.Kind == LedgerKind.Joint ? 1 : 0)
            .ThenBy(ledger => ledger.Name, StringComparer.OrdinalIgnoreCase)
            .Select(ledger => LedgerMapper.Map(ledger, profileMap))
            .ToArray();
    }

    public async Task<IReadOnlyList<JointShareDto>> ListJointSharesAsync(
        Guid ledgerId,
        CancellationToken cancellationToken)
    {
        var shares = await jointLedgers.ListSharesAsync(ledgerId, cancellationToken);
        if (shares.Count == 0)
        {
            return [];
        }

        var profileMap = (await profiles.ListAsync(cancellationToken)).ToDictionary(profile => profile.Id);
        return shares
            .OrderBy(share => share.ProfileId)
            .ThenBy(share => share.ValidFrom)
            .Select(share => JointShareMapper.Map(share, profileMap))
            .ToArray();
    }

    public async Task<OperationResult<LedgerDto>> CreateJointAsync(
        string name,
        Guid member1Id,
        Guid member2Id,
        int share1BasisPoints,
        int share2BasisPoints,
        DateOnly effectiveFrom,
        DateOnly today,
        CancellationToken cancellationToken)
    {
        var validation = await validator.ValidateCreateAsync(
            name,
            member1Id,
            member2Id,
            share1BasisPoints,
            share2BasisPoints,
            effectiveFrom,
            today,
            cancellationToken);
        if (validation.IsFailure)
        {
            return OperationResult<LedgerDto>.Failure(validation.Error!);
        }

        var context = validation.Value!;
        var ledger = Ledger.CreateJoint(context.Name);
        var joinedAt = DateTimeOffset.UtcNow;
        await ledgers.AddAsync(ledger, cancellationToken);
        await jointLedgers.AddMembersAsync(
            [
                new JointMember(ledger.Id, context.Member1.Id, joinedAt),
                new JointMember(ledger.Id, context.Member2.Id, joinedAt)
            ],
            cancellationToken);
        await jointLedgers.AddSharesAsync(
            [
                new JointShare(Guid.NewGuid(), ledger.Id, context.Member1.Id, share1BasisPoints, effectiveFrom, joinedAt),
                new JointShare(Guid.NewGuid(), ledger.Id, context.Member2.Id, share2BasisPoints, effectiveFrom, joinedAt)
            ],
            cancellationToken);
        await categories.AddAsync(Category.CreateDefaultInvestment(ledger.Id), cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        var profileMap = new Dictionary<Guid, Domain.Profiles.Profile>
        {
            [context.Member1.Id] = context.Member1,
            [context.Member2.Id] = context.Member2
        };
        return OperationResult<LedgerDto>.Success(LedgerMapper.Map(ledger, profileMap));
    }

    public async Task<OperationResult> ChangeJointSharesAsync(
        Guid ledgerId,
        Guid member1Id,
        int share1BasisPoints,
        Guid member2Id,
        int share2BasisPoints,
        DateOnly effectiveDate,
        DateOnly today,
        CancellationToken cancellationToken)
    {
        var validation = await validator.ValidateShareChangeAsync(
            ledgerId,
            member1Id,
            share1BasisPoints,
            member2Id,
            share2BasisPoints,
            effectiveDate,
            today,
            cancellationToken);
        if (validation.IsFailure)
        {
            return validation;
        }

        await jointLedgers.AddSharesAsync(
            [
                new JointShare(Guid.NewGuid(), ledgerId, member1Id, share1BasisPoints, effectiveDate, DateTimeOffset.UtcNow),
                new JointShare(Guid.NewGuid(), ledgerId, member2Id, share2BasisPoints, effectiveDate, DateTimeOffset.UtcNow)
            ],
            cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return OperationResult.Success();
    }
}
