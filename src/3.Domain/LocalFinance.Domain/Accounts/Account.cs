namespace LocalFinance.Domain.Accounts;

public enum AccountType
{
    Checking,
    Savings,
    Card,
    Cash,
    Other
}

public sealed class Account
{
    public const int MaxNameLength = 100;

    private Account()
    {
    }

    private Account(
        Guid id,
        Guid ledgerId,
        Guid? institutionId,
        string name,
        AccountType type,
        long openingBalanceCents,
        DateTimeOffset createdAt)
    {
        Id = id;
        LedgerId = ledgerId;
        InstitutionId = institutionId;
        Name = name;
        Type = type;
        OpeningBalanceCents = openingBalanceCents;
        CreatedAt = createdAt;
    }

    public Guid Id { get; private set; }

    public Guid LedgerId { get; private set; }

    public Guid? InstitutionId { get; private set; }

    public string Name { get; private set; } = string.Empty;

    public AccountType Type { get; private set; }

    public long OpeningBalanceCents { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public static Account Create(
        Guid ledgerId,
        Guid? institutionId,
        string name,
        AccountType type,
        long openingBalanceCents)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        var trimmed = name.Trim();

        if (trimmed.Length > MaxNameLength)
        {
            throw new ArgumentException($"El nombre no puede superar {MaxNameLength} caracteres.", nameof(name));
        }

        return new Account(
            Guid.NewGuid(),
            ledgerId,
            institutionId,
            trimmed,
            type,
            openingBalanceCents,
            DateTimeOffset.UtcNow);
    }
}
