using LocalFinance.Domain.Ledgers;
using LocalFinance.XCutting;

namespace LocalFinance.Application.Contracts.Ledgers;

public sealed record LedgerDto(
    Guid Id,
    LedgerKind Kind,
    string Name,
    Guid? OwnerProfileId,
    string? OwnerProfileName);

public sealed record JointShareDto(
    Guid LedgerId,
    Guid ProfileId,
    string ProfileName,
    int ShareBasisPoints,
    DateOnly ValidFrom);

public interface ILedgerService
{
    Task<IReadOnlyList<LedgerDto>> ListAsync(CancellationToken cancellationToken);

    Task<IReadOnlyList<JointShareDto>> ListJointSharesAsync(Guid ledgerId, CancellationToken cancellationToken);

    Task<OperationResult<LedgerDto>> CreateJointAsync(
        string name,
        Guid member1Id,
        Guid member2Id,
        int share1BasisPoints,
        int share2BasisPoints,
        DateOnly effectiveFrom,
        DateOnly today,
        CancellationToken cancellationToken);

    Task<OperationResult> ChangeJointSharesAsync(
        Guid ledgerId,
        Guid member1Id,
        int share1BasisPoints,
        Guid member2Id,
        int share2BasisPoints,
        DateOnly effectiveDate,
        DateOnly today,
        CancellationToken cancellationToken);
}
