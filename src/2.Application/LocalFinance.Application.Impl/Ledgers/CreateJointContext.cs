using LocalFinance.Domain.Profiles;

namespace LocalFinance.Application.Impl.Ledgers;

public sealed record CreateJointContext(
    string Name,
    Profile Member1,
    Profile Member2);
