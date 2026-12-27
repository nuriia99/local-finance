using LocalFinance.Application.Contracts.Pdf;
using LocalFinance.XCutting;

namespace LocalFinance.Application.Impl.Pdf.Extraction;

internal static class StatementRowParser
{
    public static bool TryExtractRow(
        StatementLine line,
        HeaderColumns? header,
        out ExtractedTransactionDto row)
    {
        row = default!;
        if (!TryFindDate(line, header, out var dateEndX, out var date))
        {
            return false;
        }

        var amountWords = line.Words
            .Where(word => word.X >= dateEndX - 0.1 && MoneyParser.TryParseCents(word.Text, out _))
            .ToArray();
        if (amountWords.Length == 0)
        {
            return false;
        }

        var amountWord = SelectAmountWord(amountWords, header);
        if (!MoneyParser.TryParseCents(amountWord.Text, out var amountCents))
        {
            return false;
        }

        long? balanceCents = null;
        var balanceWord = SelectBalanceWord(amountWords, amountWord, header);
        if (balanceWord is not null && MoneyParser.TryParseCents(balanceWord.Text, out var parsedBalance))
        {
            balanceCents = parsedBalance;
        }

        var description = BuildDescription(line, dateEndX, amountWord, header);
        row = new ExtractedTransactionDto(date, description, amountCents, balanceCents);
        return true;
    }

    private static bool TryFindDate(
        StatementLine line,
        HeaderColumns? header,
        out double dateEndX,
        out DateOnly date)
    {
        foreach (var word in line.Words)
        {
            if (StatementDateParser.TryParse(word.Text, out date))
            {
                dateEndX = word.X + word.Width;
                return true;
            }
        }

        var candidates = header?.ConceptX is { } conceptX
            ? line.Words.Where(word => word.X < conceptX).ToArray()
            : line.Words.Take(4).ToArray();
        for (var index = 0; index < candidates.Length; index++)
        {
            for (var count = 2; count <= 3 && index + count <= candidates.Length; count++)
            {
                var text = string.Join(' ', candidates.Skip(index).Take(count).Select(word => word.Text));
                if (!StatementDateParser.TryParse(text, out date))
                {
                    continue;
                }

                var last = candidates[index + count - 1];
                dateEndX = last.X + last.Width;
                return true;
            }
        }

        dateEndX = 0;
        date = default;
        return false;
    }

    private static string BuildDescription(
        StatementLine line,
        double dateEndX,
        PdfWorkerWordDto amountWord,
        HeaderColumns? header)
    {
        var words = line.Words.Where(word => word.X < amountWord.X - 0.1);
        if (header?.ConceptX is { } conceptX)
        {
            words = words.Where(word => word.X >= conceptX - 2);
        }
        else
        {
            words = words.Where(word => word.X >= dateEndX + 0.1
                && !StatementDateParser.TryParse(word.Text, out _));
        }

        var description = string.Join(' ', words.Select(word => word.Text).Where(text => !string.IsNullOrWhiteSpace(text))).Trim();
        return string.IsNullOrWhiteSpace(description) ? "Movimiento" : description;
    }

    private static PdfWorkerWordDto SelectAmountWord(
        IReadOnlyList<PdfWorkerWordDto> amountWords,
        HeaderColumns? header) =>
        header?.AmountX is { } amountX
            ? amountWords.OrderBy(word => Math.Abs(word.X - amountX)).First()
            : amountWords[0];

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
}
