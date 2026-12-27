using LocalFinance.XCutting;

namespace LocalFinance.Application.Contracts.Finance;

public interface ITransactionCategoryService
{
    Task<OperationResult> AssignCategoryAsync(
        Guid transactionId,
        Guid? categoryId,
        CancellationToken cancellationToken);
}
