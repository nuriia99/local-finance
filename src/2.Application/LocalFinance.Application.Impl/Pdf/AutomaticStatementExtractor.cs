using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

using LocalFinance.Application.Contracts.Pdf;
using LocalFinance.XCutting;

namespace LocalFinance.Application.Impl.Pdf;

public sealed class AutomaticStatementExtractor : IPdfStatementExtractor
{
    private static readonly Regex DatePattern = new(
        @"^(\d{1,2})[/.-](\d{1,2})[/.-](\d{2,4})$|^(\d{4})-(\d{1,2})-(\d{1,2})$",
        RegexOptions.Compiled);

    private static readonly Regex AmountPattern = new(
        @"^[+-]?\d[\d.,]*$",
        RegexOptions.Compiled);

    public OperationResult<IReadOnlyList<ExtractedTransactionDto>> Extract(PdfWorkerResponseDto response)
    {
        if (response.ProtocolVersion != 1)
        {
            return OperationResult<IReadOnlyList<ExtractedTransactionDto>>.Failure(
                "pdf_protocol_unsupported",
                "La version del worker PDF no es compatible.");
        }

        if (!string.Equals(response.Status, "ok", StringComparison.OrdinalIgnoreCase)
            || response.Pages is null
            || response.Pages.Count == 0)
        {
            return OperationResult<IReadOnlyList<ExtractedTransactionDto>>.Failure(
                response.ErrorCode ?? "pdf_no_text",
                "El PDF no contiene texto extraible.");
        }

        var lines = response.Pages.SelectMany(BuildLines).ToArray();
        var header = FindHeader(lines);
        var rows = new List<ExtractedTransactionDto>();

        foreach (var line in lines)
        {
            if (TryExtractRow(line, header, out var row))
            {
                rows.Add(row);
            }
        }

        return rows.Count == 0
            ? OperationResult<IReadOnlyList<ExtractedTransactionDto>>.Failure(
                "pdf_no_transactions",
                "No se han detectado movimientos en el PDF.")
            : OperationResult<IReadOnlyList<ExtractedTransactionDto>>.Success(rows);
    }

    private static IEnumerable<StatementLine> BuildLines(PdfWorkerPageDto page)
    {
        var currentWords = new List<PdfWorkerWordDto>();
        double? currentY = null;

        foreach (var word in page.Words.OrderByDescending(word => word.Y).ThenBy(word => word.X))
        {
            if (currentY is null || Math.Abs(currentY.Value - word.Y) <= 2.5)
            {
                currentWords.Add(word);
                currentY ??= word.Y;
                continue;
            }

            yield return new StatementLine(currentWords.OrderBy(item => item.X).ToArray());
            currentWords = [word];
            currentY = word.Y;
        }

        if (currentWords.Count > 0)
        {
            yield return new StatementLine(currentWords.OrderBy(item => item.X).ToArray());
        }
    }

    private static HeaderColumns? FindHeader(IReadOnlyList<StatementLine> lines)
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
                if (dateX is null && normalized.Contains("fecha", StringComparison.Ordinal))
                {
                    dateX = word.X;
                }
                else if (conceptX is null && (normalized.Contains("concepto", StringComparison.Ordinal)
                    || normalized.Contains("descripcion", StringComparison.Ordinal)
                    || normalized.Contains("movimiento", StringComparison.Ordinal)))
                {
                    conceptX = word.X;
                }
                else if (amountX is null && (normalized.Contains("importe", StringComparison.Ordinal)
                    || normalized.Contains("monto", StringComparison.Ordinal)
                    || normalized.Contains("cantidad", StringComparison.Ordinal)))
                {
                    amountX = word.X;
                }
                else if (balanceX is null && normalized.Contains("saldo", StringComparison.Ordinal))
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

    private static bool TryExtractRow(
        StatementLine line,
        HeaderColumns? header,
        out ExtractedTransactionDto row)
    {
        row = default!;
        var dateWord = line.Words.FirstOrDefault(word => TryParseDate(word.Text, out _));
        if (dateWord is null || !TryParseDate(dateWord.Text, out var date))
        {
            return false;
        }

        var amountWords = line.Words
            .Where(word => word.X > dateWord.X && IsAmountCandidate(word.Text))
            .ToArray();
        if (amountWords.Length == 0)
        {
            return false;
        }

        var amountWord = SelectAmountWord(amountWords, header);
        if (!TryParseAmount(amountWord.Text, out var amountCents))
        {
            return false;
        }

        var balanceWord = SelectBalanceWord(amountWords, amountWord, header);
        long? balanceCents = null;
        if (balanceWord is not null && TryParseAmount(balanceWord.Text, out var parsedBalance))
        {
            balanceCents = parsedBalance;
        }

        var descriptionWords = line.Words
            .Where(word => word.X > dateWord.X + 0.1 && word.X < amountWord.X - 0.1)
            .Select(word => word.Text)
            .Where(text => !string.IsNullOrWhiteSpace(text));
        var description = string.Join(' ', descriptionWords).Trim();

        if (string.IsNullOrWhiteSpace(description))
        {
            description = "Movimiento";
        }

        row = new ExtractedTransactionDto(date, description, amountCents, balanceCents);
        return true;
    }

    private static PdfWorkerWordDto SelectAmountWord(
        IReadOnlyList<PdfWorkerWordDto> amountWords,
        HeaderColumns? header)
    {
        return header?.AmountX is { } amountX
            ? amountWords.OrderBy(word => Math.Abs(word.X - amountX)).First()
            : amountWords[0];
    }

    private static PdfWorkerWordDto? SelectBalanceWord(
        IReadOnlyList<PdfWorkerWordDto> amountWords,
        PdfWorkerWordDto amountWord,
        HeaderColumns? header)
    {
        if (header?.BalanceX is { } balanceX)
        {
            return amountWords
                .Where(word => word.X > amountWord.X + 0.1)
                .OrderBy(word => Math.Abs(word.X - balanceX))
                .FirstOrDefault();
        }

        return amountWords.FirstOrDefault(word => word.X > amountWord.X);
    }

    private static bool IsAmountCandidate(string text)
    {
        var normalized = text.Replace("€", string.Empty, StringComparison.Ordinal)
            .Replace("EUR", string.Empty, StringComparison.OrdinalIgnoreCase)
            .Trim();

        return normalized.Length > 0 && AmountPattern.IsMatch(normalized);
    }

    private static bool TryParseDate(string text, out DateOnly date)
    {
        date = default;
        var match = DatePattern.Match(text.Trim());
        if (!match.Success)
        {
            return false;
        }

        int day;
        int month;
        int year;

        if (match.Groups[1].Success)
        {
            day = ParseInt(match.Groups[1].Value);
            month = ParseInt(match.Groups[2].Value);
            year = ParseYear(match.Groups[3].Value);
        }
        else
        {
            year = ParseInt(match.Groups[4].Value);
            month = ParseInt(match.Groups[5].Value);
            day = ParseInt(match.Groups[6].Value);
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

    private static bool TryParseAmount(string text, out long cents)
    {
        cents = 0;
        var normalized = text.Replace("€", string.Empty, StringComparison.Ordinal)
            .Replace("EUR", string.Empty, StringComparison.OrdinalIgnoreCase)
            .Replace(" ", string.Empty, StringComparison.Ordinal)
            .Trim();
        if (normalized.Length == 0)
        {
            return false;
        }

        var negative = normalized.StartsWith('-');
        if (normalized[0] is '-' or '+')
        {
            normalized = normalized[1..];
        }

        var lastComma = normalized.LastIndexOf(',');
        var lastDot = normalized.LastIndexOf('.');
        if (lastComma >= 0 && lastDot >= 0)
        {
            var decimalSeparator = lastComma > lastDot ? ',' : '.';
            var thousandsSeparator = decimalSeparator == ',' ? '.' : ',';
            normalized = normalized.Replace(thousandsSeparator.ToString(), string.Empty)
                .Replace(decimalSeparator, '.');
        }
        else if (lastComma >= 0)
        {
            normalized = normalized.Replace(',', '.');
        }
        else if (lastDot >= 0 && normalized.Count(character => character == '.') == 1)
        {
            var digitsAfterDot = normalized.Length - lastDot - 1;
            if (digitsAfterDot is 1 or 2)
            {
                // Dot is decimal.
            }
            else
            {
                normalized = normalized.Replace(".", string.Empty);
            }
        }
        else if (lastDot >= 0)
        {
            normalized = normalized.Replace(".", string.Empty);
        }

        if (!decimal.TryParse(normalized, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var value))
        {
            return false;
        }

        if (negative)
        {
            value = -value;
        }

        cents = (long)Math.Round(value * 100m, MidpointRounding.AwayFromZero);
        return true;
    }

    private static int ParseInt(string value) =>
        int.Parse(value, NumberStyles.None, CultureInfo.InvariantCulture);

    private static int ParseYear(string value)
    {
        var year = ParseInt(value);
        return year < 100 ? 2000 + year : year;
    }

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

    private sealed record StatementLine(IReadOnlyList<PdfWorkerWordDto> Words);

    private sealed record HeaderColumns(double DateX, double? ConceptX, double AmountX, double? BalanceX);
}
