using LocalFinance.Application.Contracts.Finance;
using LocalFinance.Domain.Transactions;

namespace LocalFinance.Application.Impl.Finance.Mappers;

internal static class TransactionMapper
{
    public static TransactionDto Map(Transaction transaction) =>
        new(
            transaction.Id,
            transaction.LedgerId,
            transaction.AccountId,
            transaction.Date,
            transaction.Description,
            transaction.AmountCents,
            transaction.Kind,
            transaction.CategoryId,
            transaction.TransferGroupId,
            transaction.TransferKind);
}
