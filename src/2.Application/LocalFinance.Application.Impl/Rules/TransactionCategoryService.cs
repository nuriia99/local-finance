using LocalFinance.Application.Contracts.Finance;
using LocalFinance.Domain.RepositoryContracts;
using LocalFinance.Domain.Transactions;
using LocalFinance.XCutting;

namespace LocalFinance.Application.Impl.Rules;

public sealed class TransactionCategoryService(
    ITransactionRepository transactions,
    ICategoryRepository categories,
    ICategorizationRuleRepository rules,
    RuleMatchRecorder recorder,
    IUnitOfWork unitOfWork) : ITransactionCategoryService
{
    public async Task<OperationResult> AssignCategoryAsync(
        Guid transactionId,
        Guid? categoryId,
        CancellationToken cancellationToken)
    {
        var transaction = (await transactions.GetByIdsAsync([transactionId], cancellationToken))
            .FirstOrDefault();
        if (transaction is null)
        {
            return OperationResult.Failure("transaction_not_found", "El movimiento no existe.");
        }

        if (transaction.Kind != TransactionKind.Normal)
        {
            return OperationResult.Failure("transaction_category_invalid", "Solo los movimientos normales pueden tener categoria.");
        }

        if (categoryId is { } selectedCategoryId)
        {
            var category = await categories.GetByIdAsync(selectedCategoryId, cancellationToken);
            if (category is null || category.LedgerId != transaction.LedgerId)
            {
                return OperationResult.Failure("category_not_found", "La categoria no pertenece al ledger del movimiento.");
            }
        }

        if (transaction.CategoryId == categoryId)
        {
            return OperationResult.Success();
        }

        if (transaction.CategorySource == CategorySource.Rule && transaction.AppliedRuleId is { } ruleId)
        {
            var rule = await rules.GetByIdAsync(ruleId, cancellationToken);
            if (rule is not null)
            {
                await recorder.RecordOverrideAsync(rule, transaction.Date, cancellationToken);
            }
        }

        transaction.AssignCategory(categoryId);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return OperationResult.Success();
    }
}
