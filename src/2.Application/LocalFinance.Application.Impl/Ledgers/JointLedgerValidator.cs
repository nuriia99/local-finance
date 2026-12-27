using LocalFinance.Domain.Ledgers;
using LocalFinance.Domain.Profiles;
using LocalFinance.Domain.RepositoryContracts;
using LocalFinance.XCutting;

namespace LocalFinance.Application.Impl.Ledgers;

public sealed class JointLedgerValidator(
    ILedgerRepository ledgers,
    IJointLedgerRepository jointLedgers,
    IProfileRepository profiles)
{
    public async Task<OperationResult<CreateJointContext>> ValidateCreateAsync(
        string name,
        Guid member1Id,
        Guid member2Id,
        int share1BasisPoints,
        int share2BasisPoints,
        DateOnly effectiveFrom,
        DateOnly today,
        CancellationToken cancellationToken)
    {
        var nameError = ValidateName(name, out var normalizedName);
        if (nameError is not null)
        {
            return OperationResult<CreateJointContext>.Failure(nameError);
        }

        if (member1Id == member2Id)
        {
            return OperationResult<CreateJointContext>.Failure("joint_members_invalid", "La conjunta necesita dos miembros distintos.");
        }

        var member1 = await profiles.GetByIdAsync(member1Id, cancellationToken);
        var member2 = await profiles.GetByIdAsync(member2Id, cancellationToken);
        if (member1 is null || member2 is null)
        {
            return OperationResult<CreateJointContext>.Failure("joint_member_not_found", "Uno de los miembros no existe.");
        }

        if (member1.Kind != ProfileKind.Real || member2.Kind != ProfileKind.Real)
        {
            return OperationResult<CreateJointContext>.Failure("joint_member_must_be_real", "La conjunta solo admite perfiles reales.");
        }

        var shareError = ValidateShares(member1Id, share1BasisPoints, member2Id, share2BasisPoints);
        if (shareError is not null)
        {
            return OperationResult<CreateJointContext>.Failure(shareError);
        }

        var dateValidation = JointSharePolicy.ValidateEffectiveDate([], effectiveFrom, today);
        return dateValidation.IsFailure
            ? OperationResult<CreateJointContext>.Failure(dateValidation.Error!)
            : OperationResult<CreateJointContext>.Success(new CreateJointContext(normalizedName, member1, member2));
    }

    public async Task<OperationResult> ValidateShareChangeAsync(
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

        var shareError = ValidateShares(member1Id, share1BasisPoints, member2Id, share2BasisPoints, memberIds);
        if (shareError is not null)
        {
            return OperationResult.Failure(shareError);
        }

        var history = await jointLedgers.ListSharesAsync(ledgerId, cancellationToken);
        return JointSharePolicy.ValidateEffectiveDate(history, effectiveDate, today);
    }

    private static OperationError? ValidateName(string name, out string normalizedName)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            normalizedName = string.Empty;
            return new OperationError("ledger_name_required", "El nombre de la conjunta es obligatorio.");
        }

        normalizedName = name.Trim();
        return normalizedName.Length > Ledger.MaxNameLength
            ? new OperationError("ledger_name_too_long", $"El nombre no puede superar {Ledger.MaxNameLength} caracteres.")
            : null;
    }

    private static OperationError? ValidateShares(
        Guid member1Id,
        int share1BasisPoints,
        Guid member2Id,
        int share2BasisPoints,
        IReadOnlyCollection<Guid>? memberIds = null)
    {
        var shares = new Dictionary<Guid, int>
        {
            [member1Id] = share1BasisPoints,
            [member2Id] = share2BasisPoints
        };
        var validation = JointSharePolicy.ValidateNewShares(memberIds ?? [member1Id, member2Id], shares);
        return validation.Error;
    }
}
