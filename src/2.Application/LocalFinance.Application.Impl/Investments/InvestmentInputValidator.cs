using LocalFinance.Domain.Investments;
using LocalFinance.XCutting;

namespace LocalFinance.Application.Impl.Investments;

internal static class InvestmentInputValidator
{
    public static OperationError? ValidateName(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return new OperationError("investment_name_required", "El nombre de la inversion es obligatorio.");
        }

        return name.Trim().Length > Investment.MaxNameLength
            ? new OperationError("investment_name_too_long", $"El nombre no puede superar {Investment.MaxNameLength} caracteres.")
            : null;
    }

    public static OperationError? ValidateValuation(long valueCents, DateOnly date, DateOnly today)
    {
        if (valueCents < 0)
        {
            return new OperationError("investment_value_invalid", "El valor no puede ser negativo.");
        }

        if (date == default)
        {
            return new OperationError("investment_value_date_required", "La fecha de valoracion es obligatoria.");
        }

        return date > today
            ? new OperationError("investment_value_date_future", "La fecha de valoracion no puede ser futura.")
            : null;
    }
}
