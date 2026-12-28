using System.Globalization;

using LocalFinance.Application.Contracts.Imports;
using LocalFinance.Application.Contracts.Pdf;
using LocalFinance.Presentation.WebApi.Extensions;
using LocalFinance.Presentation.WebApi.ViewModels;

namespace LocalFinance.Presentation.WebApi.Mappers;

internal static class ImportPreviewMapper
{
    public static ImportPreviewViewModel ToViewModel(PdfImportPreviewDto preview)
    {
        var rows = preview.Transactions.Select(ToFormRow).ToList();
        rows.Add(new ImportRowFormModel());
        return new ImportPreviewViewModel
        {
            PreviewId = preview.PreviewId,
            AccountName = preview.AccountName,
            InstitutionName = preview.InstitutionName,
            Rows = rows,
            InstitutionWarning = preview.InstitutionWarning
        };
    }

    public static ImportPreviewViewModel ToErrorViewModel(ConfirmImportFormModel form, string error) =>
        new()
        {
            PreviewId = form.PreviewId,
            AccountName = form.AccountName,
            InstitutionName = form.InstitutionName,
            Rows = form.Rows,
            InstitutionWarning = form.InstitutionWarning,
            Error = error
        };

    public static (IReadOnlyList<ExtractedTransactionDto> Rows, string? Error) BuildRows(
        IReadOnlyList<ImportRowFormModel>? inputRows)
    {
        var rows = new List<ExtractedTransactionDto>();
        if (inputRows is null)
        {
            return (rows, "La importacion necesita al menos un movimiento.");
        }

        for (var index = 0; index < inputRows.Count; index++)
        {
            var error = TryMapRow(inputRows[index], index + 1, out var row);
            if (error is not null)
            {
                return (rows, error);
            }

            if (row is not null)
            {
                rows.Add(row);
            }
        }

        return rows.Count == 0
            ? (rows, "La importacion necesita al menos un movimiento.")
            : (rows, null);
    }

    private static string? TryMapRow(ImportRowFormModel formRow, int rowNumber, out ExtractedTransactionDto? row)
    {
        row = null;
        if (formRow.Remove)
        {
            return null;
        }

        var isEmpty = formRow.Date is null
            && string.IsNullOrWhiteSpace(formRow.Description)
            && string.IsNullOrWhiteSpace(formRow.Amount)
            && string.IsNullOrWhiteSpace(formRow.Balance);
        if (isEmpty)
        {
            return null;
        }

        if (formRow.Date is null)
        {
            return $"Fila {rowNumber}: la fecha es obligatoria.";
        }

        if (string.IsNullOrWhiteSpace(formRow.Description))
        {
            return $"Fila {rowNumber}: el concepto es obligatorio.";
        }

        if (!Money.TryToCents(formRow.Amount, out var amountCents) || amountCents == 0)
        {
            return $"Fila {rowNumber}: el importe no es valido.";
        }

        long? balanceCents = null;
        if (!string.IsNullOrWhiteSpace(formRow.Balance))
        {
            if (!Money.TryToCents(formRow.Balance, out var parsedBalance))
            {
                return $"Fila {rowNumber}: el saldo no es valido.";
            }

            balanceCents = parsedBalance;
        }

        row = new ExtractedTransactionDto(
            formRow.Date.Value,
            formRow.Description.Trim(),
            amountCents,
            balanceCents);
        return null;
    }

    private static ImportRowFormModel ToFormRow(ExtractedTransactionDto row) =>
        new()
        {
            Date = row.Date,
            Description = row.Description,
            Amount = FormatCents(row.AmountCents),
            Balance = row.BalanceCents is { } balance ? FormatCents(balance) : null
        };

    private static string FormatCents(long cents) =>
        (cents / 100m).ToString("0.00", CultureInfo.InvariantCulture);
}
