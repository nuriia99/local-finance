using System.Globalization;
using System.Text;

using LocalFinance.Domain.Transactions;

namespace LocalFinance.Application.Impl.Export;

internal static class TransactionCsvExporter
{
    public static byte[] Build(ExportData data)
    {
        var ledgerNames = data.Ledgers.ToDictionary(ledger => ledger.Id, ledger => ledger.Name);
        var accountNames = data.Accounts.ToDictionary(account => account.Id, account => account.Name);
        var categoryNames = data.Categories.ToDictionary(category => category.Id, category => category.Name);

        var builder = new StringBuilder();
        builder.AppendLine("Fecha,Ledger,Cuenta,Concepto,Importe,Tipo,Categoria");
        foreach (var transaction in data.Transactions
            .OrderByDescending(transaction => transaction.Date)
            .ThenByDescending(transaction => transaction.CreatedAt))
        {
            var categoryName = transaction.CategoryId is { } categoryId
                ? categoryNames.GetValueOrDefault(categoryId) ?? string.Empty
                : string.Empty;
            var fields = new[]
            {
                transaction.Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                ledgerNames.GetValueOrDefault(transaction.LedgerId) ?? string.Empty,
                accountNames.GetValueOrDefault(transaction.AccountId) ?? string.Empty,
                transaction.Description,
                (transaction.AmountCents / 100m).ToString("0.00", CultureInfo.InvariantCulture),
                ResolveType(transaction),
                categoryName
            };
            builder.AppendLine(string.Join(',', fields.Select(Escape)));
        }

        return Encoding.UTF8.GetBytes(builder.ToString());
    }

    private static string ResolveType(Transaction transaction)
    {
        if (transaction.Kind == TransactionKind.Transfer)
        {
            return "Transferencia";
        }

        return transaction.AmountCents < 0 ? "Gasto" : "Ingreso";
    }

    private static string Escape(string value)
    {
        if (!value.Contains(',', StringComparison.Ordinal)
            && !value.Contains('"', StringComparison.Ordinal)
            && !value.Contains('\n', StringComparison.Ordinal)
            && !value.Contains('\r', StringComparison.Ordinal))
        {
            return value;
        }

        return $"\"{value.Replace("\"", "\"\"", StringComparison.Ordinal)}\"";
    }
}
