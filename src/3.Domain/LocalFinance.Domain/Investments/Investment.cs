namespace LocalFinance.Domain.Investments;

public sealed class Investment
{
    public const int MaxNameLength = 100;

    private Investment()
    {
    }

    private Investment(Guid id, Guid ledgerId, InvestmentKind kind, string name, DateTimeOffset createdAt)
    {
        Id = id;
        LedgerId = ledgerId;
        Kind = kind;
        Name = name;
        CreatedAt = createdAt;
    }

    public Guid Id { get; private set; }

    public Guid LedgerId { get; private set; }

    public InvestmentKind Kind { get; private set; }

    public string Name { get; private set; } = string.Empty;

    public DateTimeOffset CreatedAt { get; private set; }

    public static Investment Create(Guid ledgerId, string name, InvestmentKind kind)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        var trimmed = name.Trim();
        if (trimmed.Length > MaxNameLength)
        {
            throw new ArgumentException($"El nombre no puede superar {MaxNameLength} caracteres.", nameof(name));
        }

        return new Investment(Guid.NewGuid(), ledgerId, kind, trimmed, DateTimeOffset.UtcNow);
    }
}
