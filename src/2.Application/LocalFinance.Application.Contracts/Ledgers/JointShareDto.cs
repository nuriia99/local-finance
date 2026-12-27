namespace LocalFinance.Application.Contracts.Ledgers;

public sealed record JointShareDto(
    Guid LedgerId,
    Guid ProfileId,
    string ProfileName,
    int ShareBasisPoints,
    DateOnly ValidFrom);
