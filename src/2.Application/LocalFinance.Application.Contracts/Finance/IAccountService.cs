using LocalFinance.Domain.Accounts;
using LocalFinance.XCutting;

namespace LocalFinance.Application.Contracts.Finance;

public interface IAccountService
{
    Task<IReadOnlyList<AccountDto>> ListAsync(CancellationToken cancellationToken);

    Task<OperationResult<AccountDto>> CreateAsync(
        Guid ledgerId,
        Guid? institutionId,
        string name,
        AccountType type,
        long openingBalanceCents,
        CancellationToken cancellationToken);
}
