namespace LocalFinance.Presentation.WebApi.Extensions;

public static class Money
{
    public static long ToCents(decimal amount) =>
        (long)Math.Round(amount * 100m, MidpointRounding.AwayFromZero);
}
