using LocalFinance.Domain.Transactions;
using LocalFinance.XCutting;

namespace LocalFinance.Application.Impl.Finance;

internal static class TransactionInputValidator
{
    public static OperationError? ValidateAmount(long amountCents) =>
        amountCents <= 0
            ? new OperationError("transaction_amount_invalid", "El importe debe ser mayor que cero.")
            : null;

    public static OperationError? ValidateDescription(string description)
    {
        if (string.IsNullOrWhiteSpace(description))
        {
            return new OperationError("transaction_description_required", "La descripcion es obligatoria.");
        }

        return description.Trim().Length > Transaction.MaxDescriptionLength
            ? new OperationError("transaction_description_too_long", $"La descripcion no puede superar {Transaction.MaxDescriptionLength} caracteres.")
            : null;
    }

    public static OperationError? ValidateAmountAndDescription(long amountCents, string description) =>
        ValidateAmount(amountCents) ?? ValidateDescription(description);
}
