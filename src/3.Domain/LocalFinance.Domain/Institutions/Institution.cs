namespace LocalFinance.Domain.Institutions;

public sealed class Institution
{
    public const int MaxNameLength = 100;

    private Institution()
    {
    }

    private Institution(Guid id, Guid ledgerId, string name, DateTimeOffset createdAt)
    {
        Id = id;
        LedgerId = ledgerId;
        Name = name;
        CreatedAt = createdAt;
    }

    public Guid Id { get; private set; }

    public Guid LedgerId { get; private set; }

    public string Name { get; private set; } = string.Empty;

    public DateTimeOffset CreatedAt { get; private set; }

    public static Institution Create(Guid ledgerId, string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        var trimmed = name.Trim();

        if (trimmed.Length > MaxNameLength)
        {
            throw new ArgumentException($"El nombre no puede superar {MaxNameLength} caracteres.", nameof(name));
        }

        return new Institution(Guid.NewGuid(), ledgerId, trimmed, DateTimeOffset.UtcNow);
    }
}
