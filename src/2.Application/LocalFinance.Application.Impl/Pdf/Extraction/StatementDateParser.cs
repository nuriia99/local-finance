using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace LocalFinance.Application.Impl.Pdf.Extraction;

internal static class StatementDateParser
{
    private static readonly Regex NumericDatePattern = new(
        @"^(?<first>\d{1,4})[\/.\-](?<second>\d{1,2})[\/.\-](?<third>\d{2,4})$",
        RegexOptions.Compiled);

    private static readonly Regex NamedMonthDatePattern = new(
        @"^(?<day>\d{1,2})[\s\/.\-](?<month>[a-zA-Z]{3,})[\s\/.\-](?<year>\d{2,4})$",
        RegexOptions.Compiled);

    private static readonly Dictionary<string, int> MonthNames = new(StringComparer.Ordinal)
    {
        ["ene"] = 1,
        ["jan"] = 1,
        ["feb"] = 2,
        ["mar"] = 3,
        ["abr"] = 4,
        ["apr"] = 4,
        ["may"] = 5,
        ["jun"] = 6,
        ["jul"] = 7,
        ["ago"] = 8,
        ["aug"] = 8,
        ["sep"] = 9,
        ["set"] = 9,
        ["oct"] = 10,
        ["nov"] = 11,
        ["dic"] = 12,
        ["dec"] = 12
    };

    public static bool TryParse(string text, out DateOnly date)
    {
        date = default;
        var trimmed = text.Trim();
        var numeric = NumericDatePattern.Match(trimmed);
        if (numeric.Success)
        {
            return TryBuildNumericDate(numeric, out date);
        }

        var named = NamedMonthDatePattern.Match(trimmed);
        return named.Success && TryBuildNamedMonthDate(named, out date);
    }

    private static bool TryBuildNumericDate(Match match, out DateOnly date)
    {
        date = default;
        var first = match.Groups["first"].Value;
        var second = match.Groups["second"].Value;
        var third = match.Groups["third"].Value;

        int year;
        int month;
        int day;
        if (first.Length == 4)
        {
            year = ParseInt(first);
            month = ParseInt(second);
            day = ParseInt(third);
        }
        else
        {
            day = ParseInt(first);
            month = ParseInt(second);
            year = ParseYear(third);
        }

        return TryCreateDate(year, month, day, out date);
    }

    private static bool TryBuildNamedMonthDate(Match match, out DateOnly date)
    {
        date = default;
        var monthToken = Normalize(match.Groups["month"].Value);
        if (monthToken.Length < 3 || !MonthNames.TryGetValue(monthToken[..3], out var month))
        {
            return false;
        }

        var day = ParseInt(match.Groups["day"].Value);
        var year = ParseYear(match.Groups["year"].Value);
        return TryCreateDate(year, month, day, out date);
    }

    private static bool TryCreateDate(int year, int month, int day, out DateOnly date)
    {
        date = default;
        if (year is < 1900 or > 2100 || month is < 1 or > 12 || day < 1)
        {
            return false;
        }

        try
        {
            date = new DateOnly(year, month, day);
            return true;
        }
        catch (ArgumentOutOfRangeException)
        {
            return false;
        }
    }

    private static int ParseInt(string value) =>
        int.Parse(value, NumberStyles.None, CultureInfo.InvariantCulture);

    private static int ParseYear(string value)
    {
        var year = ParseInt(value);
        return year < 100 ? 2000 + year : year;
    }

    private static string Normalize(string value)
    {
        var decomposed = value.Trim().ToLowerInvariant().Normalize(NormalizationForm.FormD);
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
