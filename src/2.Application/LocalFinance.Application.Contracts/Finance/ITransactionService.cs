using LocalFinance.Domain.Transactions;
using LocalFinance.XCutting;

namespace LocalFinance.Application.Contracts.Finance;

public interface ITransactionService
{
    Task<IReadOnlyList<TransactionDto>> ListAsync(CancellationToken cancellationToken);

    Task<OperationResult<TransactionDto>> AddExpenseAsync(
        Guid accountId,
        Guid? categoryId,
        DateOnly date,
        string description,
        long amountCents,
        CancellationToken cancellationToken);

    Task<OperationResult<TransactionDto>> AddIncomeAsync(
        Guid accountId,
        Guid? categoryId,
        DateOnly date,
        string description,
        long amountCents,
        CancellationToken cancellationToken);

    Task<OperationResult> AddTransferAsync(
        Guid fromAccountId,
        Guid toAccountId,
        TransferKind transferKind,
        DateOnly date,
        string description,
        long amountCents,
        CancellationToken cancellationToken);
}
