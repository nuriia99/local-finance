using LocalFinance.XCutting;

namespace LocalFinance.Application.Contracts.Ledgers;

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
