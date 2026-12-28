namespace LocalFinance.Domain.Investments;

public sealed class InvestmentValuation
{
    private InvestmentValuation()
    {
    }

    private InvestmentValuation(
        Guid id,
        Guid investmentId,
        DateOnly date,
        long valueCents,
        DateTimeOffset createdAt)
    {
        Id = id;
        InvestmentId = investmentId;
        Date = date;
        ValueCents = valueCents;
        CreatedAt = createdAt;
    }

    public Guid Id { get; private set; }

    public Guid InvestmentId { get; private set; }

    public DateOnly Date { get; private set; }

    public long ValueCents { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public static InvestmentValuation Create(Guid investmentId, DateOnly date, long valueCents)
    {
        if (date == default)
        {
            throw new ArgumentException("La fecha de valoracion es obligatoria.", nameof(date));
        }

        if (valueCents < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(valueCents), "El valor no puede ser negativo.");
        }

        return new InvestmentValuation(Guid.NewGuid(), investmentId, date, valueCents, DateTimeOffset.UtcNow);
    }
}
