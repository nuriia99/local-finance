using LocalFinance.XCutting;

namespace LocalFinance.Domain.Ledgers;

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

    public static long Allocate(long amountCents, int shareBasisPoints) =>
        (long)Math.Round(
            amountCents * (decimal)shareBasisPoints / JointShare.TotalBasisPoints,
            MidpointRounding.AwayFromZero);
}
