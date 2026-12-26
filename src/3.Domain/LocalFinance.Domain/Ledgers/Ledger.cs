namespace LocalFinance.Domain.Ledgers;

public enum LedgerKind
{
    Personal,
    Joint,
    Demo
}

public sealed class Ledger
{
    public const int MaxNameLength = 80;

    private Ledger()
    {
    }

    private Ledger(Guid id, LedgerKind kind, string name, Guid? ownerProfileId, DateTimeOffset createdAt)
    {
        Id = id;
        Kind = kind;
        Name = name;
        OwnerProfileId = ownerProfileId;
        CreatedAt = createdAt;
    }

    public Guid Id { get; private set; }

    public LedgerKind Kind { get; private set; }

    public string Name { get; private set; } = string.Empty;

    public Guid? OwnerProfileId { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public static Ledger CreatePersonal(Guid ownerProfileId, string name = "Personal") =>
        Create(LedgerKind.Personal, NormalizeName(name), ownerProfileId);

    public static Ledger CreateDemo(Guid ownerProfileId) =>
        Create(LedgerKind.Demo, "Demo", ownerProfileId);

    public static Ledger CreateJoint(string name) =>
        Create(LedgerKind.Joint, NormalizeName(name), null);

    private static Ledger Create(LedgerKind kind, string name, Guid? ownerProfileId) =>
        new(Guid.NewGuid(), kind, name, ownerProfileId, DateTimeOffset.UtcNow);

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
