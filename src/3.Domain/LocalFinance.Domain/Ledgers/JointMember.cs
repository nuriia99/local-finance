namespace LocalFinance.Domain.Ledgers;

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
