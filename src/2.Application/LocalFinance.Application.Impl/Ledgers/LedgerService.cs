using LocalFinance.Application.Contracts.Ledgers;
using LocalFinance.Domain.Categories;
using LocalFinance.Domain.Ledgers;
using LocalFinance.Domain.Profiles;
using LocalFinance.Domain.RepositoryContracts;
using LocalFinance.XCutting;

namespace LocalFinance.Application.Impl.Ledgers;

public sealed class LedgerService(
    ILedgerRepository ledgers,
    IJointLedgerRepository jointLedgers,
    IProfileRepository profiles,
    ICategoryRepository categories,
    IUnitOfWork unitOfWork) : ILedgerService
{
    public async Task<IReadOnlyList<LedgerDto>> ListAsync(CancellationToken cancellationToken)
    {
        var all = await ledgers.ListAsync(cancellationToken);
        var profileMap = (await profiles.ListAsync(cancellationToken)).ToDictionary(profile => profile.Id);

        return all
            .OrderBy(ledger => ledger.Kind == LedgerKind.Demo ? 2 : ledger.Kind == LedgerKind.Joint ? 1 : 0)
            .ThenBy(ledger => ledger.Name, StringComparer.OrdinalIgnoreCase)
            .Select(ledger => ToDto(ledger, profileMap))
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
            .Select(share => new JointShareDto(
                share.LedgerId,
                share.ProfileId,
                profileMap.GetValueOrDefault(share.ProfileId)?.Name ?? "Desconocido",
                share.ShareBasisPoints,
                share.ValidFrom))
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
        if (string.IsNullOrWhiteSpace(name))
        {
            return OperationResult<LedgerDto>.Failure("ledger_name_required", "El nombre de la conjunta es obligatorio.");
        }

        var trimmed = name.Trim();
        if (trimmed.Length > Ledger.MaxNameLength)
        {
            return OperationResult<LedgerDto>.Failure("ledger_name_too_long", $"El nombre no puede superar {Ledger.MaxNameLength} caracteres.");
        }

        if (member1Id == member2Id)
        {
            return OperationResult<LedgerDto>.Failure("joint_members_invalid", "La conjunta necesita dos miembros distintos.");
        }

        var member1 = await profiles.GetByIdAsync(member1Id, cancellationToken);
        var member2 = await profiles.GetByIdAsync(member2Id, cancellationToken);
        if (member1 is null || member2 is null)
        {
            return OperationResult<LedgerDto>.Failure("joint_member_not_found", "Uno de los miembros no existe.");
        }

        if (member1.Kind != ProfileKind.Real || member2.Kind != ProfileKind.Real)
        {
            return OperationResult<LedgerDto>.Failure("joint_member_must_be_real", "La conjunta solo admite perfiles reales.");
        }

        var shares = new Dictionary<Guid, int>
        {
            [member1Id] = share1BasisPoints,
            [member2Id] = share2BasisPoints
        };

        var shareValidation = JointSharePolicy.ValidateNewShares([member1Id, member2Id], shares);
        if (shareValidation.IsFailure)
        {
            return OperationResult<LedgerDto>.Failure(shareValidation.Error!);
        }

        var dateValidation = JointSharePolicy.ValidateEffectiveDate([], effectiveFrom, today);
        if (dateValidation.IsFailure)
        {
            return OperationResult<LedgerDto>.Failure(dateValidation.Error!);
        }

        var ledger = Ledger.CreateJoint(trimmed);
        var category = Category.CreateDefaultInvestment(ledger.Id);
        var joinedAt = DateTimeOffset.UtcNow;

        await ledgers.AddAsync(ledger, cancellationToken);
        await jointLedgers.AddMembersAsync(
            [
                new JointMember(ledger.Id, member1Id, joinedAt),
                new JointMember(ledger.Id, member2Id, joinedAt)
            ],
            cancellationToken);
        await jointLedgers.AddSharesAsync(
            [
                new JointShare(Guid.NewGuid(), ledger.Id, member1Id, share1BasisPoints, effectiveFrom, DateTimeOffset.UtcNow),
                new JointShare(Guid.NewGuid(), ledger.Id, member2Id, share2BasisPoints, effectiveFrom, DateTimeOffset.UtcNow)
            ],
            cancellationToken);
        await categories.AddAsync(category, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        var profileMap = new Dictionary<Guid, Profile>
        {
            [member1.Id] = member1,
            [member2.Id] = member2
        };
        return OperationResult<LedgerDto>.Success(ToDto(ledger, profileMap));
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
        var ledger = await ledgers.GetByIdAsync(ledgerId, cancellationToken);
        if (ledger is null || ledger.Kind != LedgerKind.Joint)
        {
            return OperationResult.Failure("joint_ledger_not_found", "La conjunta no existe.");
        }

        if (member1Id == member2Id)
        {
            return OperationResult.Failure("joint_members_invalid", "La conjunta necesita dos miembros distintos.");
        }

        var members = await jointLedgers.ListMembersAsync(ledgerId, cancellationToken);
        var memberIds = members.Select(member => member.ProfileId).ToHashSet();
        if (memberIds.Count != 2 || !memberIds.Contains(member1Id) || !memberIds.Contains(member2Id))
        {
            return OperationResult.Failure("joint_members_invalid", "Los miembros no pertenecen a esa conjunta.");
        }

        var shares = new Dictionary<Guid, int>
        {
            [member1Id] = share1BasisPoints,
            [member2Id] = share2BasisPoints
        };

        var shareValidation = JointSharePolicy.ValidateNewShares(memberIds.ToArray(), shares);
        if (shareValidation.IsFailure)
        {
            return shareValidation;
        }

        var history = await jointLedgers.ListSharesAsync(ledgerId, cancellationToken);
        var dateValidation = JointSharePolicy.ValidateEffectiveDate(history, effectiveDate, today);
        if (dateValidation.IsFailure)
        {
            return dateValidation;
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

    private static LedgerDto ToDto(Ledger ledger, IReadOnlyDictionary<Guid, Profile> profiles)
    {
        var ownerName = ledger.OwnerProfileId is { } ownerId
            ? profiles.GetValueOrDefault(ownerId)?.Name
            : null;

        return new LedgerDto(ledger.Id, ledger.Kind, ledger.Name, ledger.OwnerProfileId, ownerName);
    }
}
