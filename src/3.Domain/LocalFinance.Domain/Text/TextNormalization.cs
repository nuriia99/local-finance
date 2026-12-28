using System.Globalization;
using System.Text;

namespace LocalFinance.Domain.Text;

public static class TextNormalization
{
    private static readonly HashSet<string> StopWords =
    [
        "pago", "compra", "tarjeta", "transferencia", "recibo", "domiciliacion",
        "movimiento", "cuota", "online", "debito", "credito", "datafono",
        "operacion", "internet", "movil", "para", "desde", "sobre", "mes", "por"
    ];

    public static string Normalize(string value)
    {
        var trimmed = (value ?? string.Empty).Trim().ToLowerInvariant();
        var decomposed = trimmed.Normalize(NormalizationForm.FormD);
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

    public static IReadOnlyList<string> SignificantTokens(string value)
    {
        var normalized = Normalize(value);
        var tokens = new List<string>();
        var current = new StringBuilder();
        foreach (var character in normalized)
        {
            if (char.IsLetterOrDigit(character))
            {
                current.Append(character);
                continue;
            }

            FlushToken(current, tokens);
        }

        FlushToken(current, tokens);
        return tokens;
    }

    public static bool AreDescriptionsSimilar(string first, string second)
    {
        var firstNormalized = Normalize(first);
        var secondNormalized = Normalize(second);
        if (string.Equals(firstNormalized, secondNormalized, StringComparison.Ordinal))
        {
            return true;
        }

        if (firstNormalized.Length >= 4
            && secondNormalized.Length >= 4
            && (firstNormalized.Contains(secondNormalized, StringComparison.Ordinal)
                || secondNormalized.Contains(firstNormalized, StringComparison.Ordinal)))
        {
            return true;
        }

        var firstTokens = SignificantTokens(first);
        var secondTokens = SignificantTokens(second).ToHashSet(StringComparer.Ordinal);
        return firstTokens.Any(secondTokens.Contains);
    }

    private static void FlushToken(StringBuilder current, ICollection<string> tokens)
    {
        if (current.Length == 0)
        {
            return;
        }

        var token = current.ToString();
        current.Clear();
        if (token.Length < 3 || token.All(char.IsDigit) || StopWords.Contains(token))
        {
            return;
        }

        tokens.Add(token);
    }
}
