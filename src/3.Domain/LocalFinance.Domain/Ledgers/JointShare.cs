namespace LocalFinance.Domain.Ledgers;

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
