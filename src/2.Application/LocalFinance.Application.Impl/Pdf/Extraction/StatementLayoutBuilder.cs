using LocalFinance.Application.Contracts.Pdf;

namespace LocalFinance.Application.Impl.Pdf.Extraction;

internal static class StatementLayoutBuilder
{
    private const double LineTolerance = 2.5;

    public static IReadOnlyList<StatementLine> Build(IReadOnlyList<PdfWorkerPageDto> pages)
    {
        var lines = new List<StatementLine>();
        foreach (var page in pages)
        {
            BuildPage(page, lines);
        }

        return lines;
    }

    private static void BuildPage(PdfWorkerPageDto page, ICollection<StatementLine> lines)
    {
        var currentWords = new List<PdfWorkerWordDto>();
        double? currentY = null;

        foreach (var word in page.Words.OrderByDescending(word => word.Y).ThenBy(word => word.X))
        {
            if (currentY is null || Math.Abs(currentY.Value - word.Y) <= LineTolerance)
            {
                currentWords.Add(word);
                currentY ??= word.Y;
                continue;
            }

            lines.Add(new StatementLine(currentWords.OrderBy(item => item.X).ToArray()));
            currentWords = [word];
            currentY = word.Y;
        }

        if (currentWords.Count > 0)
        {
            lines.Add(new StatementLine(currentWords.OrderBy(item => item.X).ToArray()));
        }
    }
}
