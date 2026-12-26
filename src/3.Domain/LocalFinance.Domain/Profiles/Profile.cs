namespace LocalFinance.Domain.Profiles;

public enum ProfileKind
{
    Real,
    Demo
}

public sealed class Profile
{
    public const int MaxNameLength = 80;

    private Profile()
    {
    }

    private Profile(Guid id, string name, ProfileKind kind, DateTimeOffset createdAt)
    {
        Id = id;
        Name = name;
        Kind = kind;
        CreatedAt = createdAt;
    }

    public Guid Id { get; private set; }

    public string Name { get; private set; } = string.Empty;

    public ProfileKind Kind { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public static Profile CreateReal(string name) => Create(name, ProfileKind.Real);

    public static Profile CreateDemo() => Create("Demo", ProfileKind.Demo);

    private static Profile Create(string name, ProfileKind kind)
    {
        var normalized = NormalizeName(name);
        return new Profile(Guid.NewGuid(), normalized, kind, DateTimeOffset.UtcNow);
    }

    private static string NormalizeName(string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        var trimmed = name.Trim();

        if (trimmed.Length > MaxNameLength)
        {
            throw new ArgumentException($"El nombre no puede superar {MaxNameLength} caracteres.", nameof(name));
        }

        return trimmed;
    }
}
