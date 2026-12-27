using LocalFinance.Application.Contracts.Pdf;
using LocalFinance.XCutting;

namespace LocalFinance.Application.Impl.Imports;

internal static class PdfImportRowValidator
{
    private const int MaxImportRows = 5000;

    public static OperationError? Validate(IReadOnlyList<ExtractedTransactionDto>? rows)
    {
        if (rows is null || rows.Count == 0)
        {
            return new OperationError("import_rows_required", "La importacion necesita al menos un movimiento.");
        }

        if (rows.Count > MaxImportRows)
        {
            return new OperationError("import_rows_invalid", "La importacion tiene demasiados movimientos.");
        }

        foreach (var row in rows)
        {
            if (row.Date == default
                || string.IsNullOrWhiteSpace(row.Description)
                || row.AmountCents == 0)
            {
                return new OperationError("import_row_invalid", "Revisa las fechas, conceptos e importes antes de confirmar.");
            }
        }

        return null;
    }
}
