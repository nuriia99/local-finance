using LocalFinance.XCutting;

namespace LocalFinance.Presentation.WebApi.Extensions;

public static class Money
{
    public static long ToCents(decimal amount) =>
        (long)Math.Round(amount * 100m, MidpointRounding.AwayFromZero);

    public static bool TryToCents(string? text, out long cents) =>
        MoneyParser.TryParseCents(text, out cents);
}
