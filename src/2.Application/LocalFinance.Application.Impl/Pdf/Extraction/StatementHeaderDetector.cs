using System.Globalization;
using System.Text;

namespace LocalFinance.Application.Impl.Pdf.Extraction;

internal static class StatementHeaderDetector
{
    public static HeaderColumns? FindHeader(IReadOnlyList<StatementLine> lines)
    {
        foreach (var line in lines)
        {
            double? dateX = null;
            double? conceptX = null;
            double? amountX = null;
            double? balanceX = null;

            foreach (var word in line.Words)
            {
                var normalized = Normalize(word.Text);
                if (dateX is null && IsDateHeader(normalized))
                {
                    dateX = word.X;
                }
                else if (conceptX is null && IsConceptHeader(normalized))
                {
                    conceptX = word.X;
                }
                else if (amountX is null && IsAmountHeader(normalized))
                {
                    amountX = word.X;
                }
                else if (balanceX is null && IsBalanceHeader(normalized))
                {
                    balanceX = word.X;
                }
            }

            if (dateX is not null && amountX is not null)
            {
                return new HeaderColumns(dateX.Value, conceptX, amountX.Value, balanceX);
            }
        }

        return null;
    }

    private static bool IsDateHeader(string normalized) =>
        normalized.Contains("fecha", StringComparison.Ordinal) || normalized is "f." or "f";

    private static bool IsConceptHeader(string normalized) =>
        normalized.Contains("concepto", StringComparison.Ordinal)
        || normalized.Contains("descripcion", StringComparison.Ordinal)
        || normalized.Contains("movimiento", StringComparison.Ordinal)
        || normalized.Contains("detalle", StringComparison.Ordinal)
        || normalized.Contains("leyenda", StringComparison.Ordinal)
        || normalized == "operacion";

    private static bool IsAmountHeader(string normalized) =>
        normalized.Contains("importe", StringComparison.Ordinal)
        || normalized.Contains("monto", StringComparison.Ordinal)
        || normalized.Contains("cantidad", StringComparison.Ordinal);

    private static bool IsBalanceHeader(string normalized) =>
        normalized.Contains("saldo", StringComparison.Ordinal) || normalized == "balance";

    private static string Normalize(string text)
    {
        var decomposed = text.Trim().ToLowerInvariant().Normalize(NormalizationForm.FormD);
        var builder = new StringBuilder(decomposed.Length);
        foreach (var character in decomposed)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(character) != UnicodeCategory.NonSpacingMark)
            {
                builder.Append(character);
            }
        }

        return builder.ToString();
    }
}
