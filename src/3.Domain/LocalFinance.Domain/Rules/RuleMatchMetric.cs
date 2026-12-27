namespace LocalFinance.Domain.Rules;

public sealed class RuleMatchMetric
{
    public const int PeriodLength = 7;

    private RuleMatchMetric()
    {
    }

    private RuleMatchMetric(Guid id, Guid ledgerId, Guid ruleId, string period, int matched, int manualOverrides)
    {
        Id = id;
        LedgerId = ledgerId;
        RuleId = ruleId;
        Period = period;
        Matched = matched;
        ManualOverrides = manualOverrides;
    }

    public Guid Id { get; private set; }

    public Guid LedgerId { get; private set; }

    public Guid RuleId { get; private set; }

    public string Period { get; private set; } = string.Empty;

    public int Matched { get; private set; }

    public int ManualOverrides { get; private set; }

    public void IncrementMatched() => Matched++;

    public void IncrementManualOverrides() => ManualOverrides++;

    public static RuleMatchMetric Create(Guid ledgerId, Guid ruleId, string period)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(period);
        if (period.Length != PeriodLength)
        {
            throw new ArgumentException($"El periodo debe tener {PeriodLength} caracteres (yyyy-MM).", nameof(period));
        }

        return new RuleMatchMetric(Guid.NewGuid(), ledgerId, ruleId, period, 0, 0);
    }

    public static string PeriodFor(DateOnly date) => $"{date.Year:D4}-{date.Month:D2}";
}
