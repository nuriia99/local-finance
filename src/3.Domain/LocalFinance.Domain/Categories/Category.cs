namespace LocalFinance.Domain.Categories;

public sealed class Category
{
    public const string DefaultInvestmentName = "Inversión";
    public const int MaxNameLength = 80;

    private Category()
    {
    }

    private Category(Guid id, Guid ledgerId, string name, DateTimeOffset createdAt)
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

    public static Category Create(Guid ledgerId, string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        var trimmed = name.Trim();

        if (trimmed.Length > MaxNameLength)
        {
            throw new ArgumentException($"El nombre no puede superar {MaxNameLength} caracteres.", nameof(name));
        }

        return new Category(Guid.NewGuid(), ledgerId, trimmed, DateTimeOffset.UtcNow);
    }

    public static Category CreateDefaultInvestment(Guid ledgerId) =>
        Create(ledgerId, DefaultInvestmentName);
}
