using System.Globalization;
using System.Text.RegularExpressions;

namespace LocalFinance.XCutting;

public static class MoneyParser
{
    private static readonly Regex ThousandsWithCommaPattern = new(
        @"^\d{1,3}(,\d{3})+$",
        RegexOptions.Compiled);

    private static readonly Regex ThousandsWithDotPattern = new(
        @"^\d{1,3}(\.\d{3})+$",
        RegexOptions.Compiled);

    public static bool TryParseCents(string? text, out long cents)
    {
        cents = 0;
        if (string.IsNullOrWhiteSpace(text))
        {
            return false;
        }

        var normalized = Clean(text);
        if (normalized.Length == 0)
        {
            return false;
        }

        var negative = false;
        if (normalized.StartsWith('(') && normalized.EndsWith(')'))
        {
            negative = true;
            normalized = normalized[1..^1];
        }

        if (normalized.StartsWith('-'))
        {
            negative = true;
            normalized = normalized[1..];
        }
        else if (normalized.StartsWith('+'))
        {
            normalized = normalized[1..];
        }

        if (normalized.EndsWith('-'))
        {
            negative = true;
            normalized = normalized[..^1];
        }
        else if (normalized.EndsWith('+'))
        {
            normalized = normalized[..^1];
        }

        if (!TryNormalizeSeparators(normalized, out var invariantValue))
        {
            return false;
        }

        if (!decimal.TryParse(
            invariantValue,
            NumberStyles.AllowDecimalPoint,
            CultureInfo.InvariantCulture,
            out var value))
        {
            return false;
        }

        if (negative)
        {
            value = -value;
        }

        try
        {
            cents = checked((long)Math.Round(value * 100m, MidpointRounding.AwayFromZero));
            return true;
        }
        catch (OverflowException)
        {
            return false;
        }
    }

    private static string Clean(string text)
    {
        var value = text.Trim();
        var replacements = new (string From, string To)[]
        {
            ("\u00A0", string.Empty),
            (" ", string.Empty),
            ("\u20AC", string.Empty),
            ("\u00A3", string.Empty),
            ("$", string.Empty),
            ("?", string.Empty),
            ("EUR", string.Empty),
            ("USD", string.Empty),
            ("GBP", string.Empty),
            ("'", string.Empty)
        };
        foreach (var (from, to) in replacements)
        {
            value = value.Replace(from, to, StringComparison.OrdinalIgnoreCase);
        }

        return value;
    }

    private static bool TryNormalizeSeparators(string value, out string normalized)
    {
        normalized = value;
        var lastComma = value.LastIndexOf(',');
        var lastDot = value.LastIndexOf('.');
        if (lastComma >= 0 && lastDot >= 0)
        {
            var decimalSeparator = lastComma > lastDot ? ',' : '.';
            var thousandsSeparator = decimalSeparator == ',' ? '.' : ',';
            normalized = value
                .Replace(thousandsSeparator.ToString(), string.Empty, StringComparison.Ordinal)
                .Replace(decimalSeparator, '.');
        }
        else if (lastComma >= 0)
        {
            normalized = ThousandsWithCommaPattern.IsMatch(value)
                ? value.Replace(",", string.Empty, StringComparison.Ordinal)
                : value.Replace(',', '.');
        }
        else if (lastDot >= 0)
        {
            if (ThousandsWithDotPattern.IsMatch(value))
            {
                normalized = value.Replace(".", string.Empty, StringComparison.Ordinal);
            }
            else
            {
                var digitsAfterDot = value.Length - lastDot - 1;
                if (digitsAfterDot is not (1 or 2))
                {
                    normalized = value.Replace(".", string.Empty, StringComparison.Ordinal);
                }
            }
        }

        if (normalized.Length == 0 || normalized.Any(character => !char.IsDigit(character) && character != '.'))
        {
            return false;
        }

        return normalized.Count(character => character == '.') <= 1
            && normalized != ".";
    }
}
