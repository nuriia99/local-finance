using LocalFinance.XCutting;

namespace LocalFinance.Domain.Ledgers;

public enum LedgerKind
{
    Personal,
    Joint,
    Demo
}

public sealed class Ledger
{
    public const int MaxNameLength = 80;

    private Ledger()
    {
    }

    private Ledger(Guid id, LedgerKind kind, string name, Guid? ownerProfileId, DateTimeOffset createdAt)
    {
        Id = id;
        Kind = kind;
        Name = name;
        OwnerProfileId = ownerProfileId;
        CreatedAt = createdAt;
    }

    public Guid Id { get; private set; }

    public LedgerKind Kind { get; private set; }

    public string Name { get; private set; } = string.Empty;

    public Guid? OwnerProfileId { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public static Ledger CreatePersonal(Guid ownerProfileId, string name = "Personal") =>
        Create(LedgerKind.Personal, NormalizeName(name), ownerProfileId);

    public static Ledger CreateDemo(Guid ownerProfileId) =>
        Create(LedgerKind.Demo, "Demo", ownerProfileId);

    public static Ledger CreateJoint(string name) =>
        Create(LedgerKind.Joint, NormalizeName(name), null);

    private static Ledger Create(LedgerKind kind, string name, Guid? ownerProfileId) =>
        new(Guid.NewGuid(), kind, name, ownerProfileId, DateTimeOffset.UtcNow);

    private static string NormalizeName(string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        var trimmed = name.Trim();

        if (trimmed.Length > MaxNameLength)
        {
            throw new ArgumentException($"El nombre no puede superar {MaxNameLength} caracteres.", nameof(name));
        }

        return trimmed;
    }
}

public sealed class JointMember
{
    private JointMember()
    {
    }

    public JointMember(Guid ledgerId, Guid profileId, DateTimeOffset joinedAt)
    {
        LedgerId = ledgerId;
        ProfileId = profileId;
        JoinedAt = joinedAt;
    }

    public Guid LedgerId { get; private set; }

    public Guid ProfileId { get; private set; }

    public DateTimeOffset JoinedAt { get; private set; }
}

public sealed class JointShare
{
    public const int TotalBasisPoints = 10_000;

    private JointShare()
    {
    }

    public JointShare(
        Guid id,
        Guid ledgerId,
        Guid profileId,
        int shareBasisPoints,
        DateOnly validFrom,
        DateTimeOffset createdAt)
    {
        if (shareBasisPoints is <= 0 or >= TotalBasisPoints)
        {
            throw new ArgumentOutOfRangeException(nameof(shareBasisPoints), "El porcentaje debe estar entre 1 y 9999 basis points.");
        }

        Id = id;
        LedgerId = ledgerId;
        ProfileId = profileId;
        ShareBasisPoints = shareBasisPoints;
        ValidFrom = validFrom;
        CreatedAt = createdAt;
    }

    public Guid Id { get; private set; }

    public Guid LedgerId { get; private set; }

    public Guid ProfileId { get; private set; }

    public int ShareBasisPoints { get; private set; }

    public DateOnly ValidFrom { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }
}

public static class JointSharePolicy
{
    public static OperationResult ValidateNewShares(
        IReadOnlyCollection<Guid> memberProfileIds,
        IReadOnlyDictionary<Guid, int> newShares)
    {
        if (memberProfileIds.Count != 2 || memberProfileIds.Distinct().Count() != 2)
        {
            return OperationResult.Failure("joint_members_invalid", "Una conjunta debe tener exactamente dos miembros distintos.");
        }

        if (newShares.Count != 2 || !memberProfileIds.All(newShares.ContainsKey))
        {
            return OperationResult.Failure("joint_shares_invalid", "Debe indicar un porcentaje para cada miembro.");
        }

        var values = newShares.Values.ToArray();
        if (values.Any(value => value is <= 0 or >= JointShare.TotalBasisPoints))
        {
            return OperationResult.Failure("joint_share_out_of_range", "Cada porcentaje debe estar entre 1 % y 99 %.");
        }

        if (values.Sum() != JointShare.TotalBasisPoints)
        {
            return OperationResult.Failure("joint_shares_sum_invalid", "Los porcentajes de la conjunta deben sumar 100 %.");
        }

        return OperationResult.Success();
    }

    public static OperationResult ValidateEffectiveDate(
        IEnumerable<JointShare> history,
        DateOnly effectiveDate,
        DateOnly today)
    {
        if (effectiveDate < today)
        {
            return OperationResult.Failure("joint_share_date_in_past", "El cambio de porcentaje no puede aplicarse al pasado.");
        }

        if (history.Any(share => share.ValidFrom == effectiveDate))
        {
            return OperationResult.Failure("joint_share_date_duplicate", "Ya existe un reparto con esa fecha de vigencia.");
        }

        return OperationResult.Success();
    }

    public static int ResolveShareBasisPoints(
        IEnumerable<JointShare> history,
        Guid profileId,
        DateOnly date)
    {
        return history
            .Where(share => share.ProfileId == profileId && share.ValidFrom <= date)
            .OrderByDescending(share => share.ValidFrom)
            .Select(share => share.ShareBasisPoints)
            .FirstOrDefault();
    }
}
