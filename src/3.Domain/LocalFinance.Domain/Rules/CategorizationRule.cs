using LocalFinance.Domain.Text;

namespace LocalFinance.Domain.Rules;

public sealed class CategorizationRule
{
    public const int MaxNameLength = 100;
    public const int MaxPatternLength = 200;

    private CategorizationRule()
    {
    }

    private CategorizationRule(
        Guid id,
        Guid ledgerId,
        string name,
        string matchPattern,
        Guid categoryId,
        int priority,
        bool isActive,
        int matchCount,
        int manualOverrideCount,
        DateTimeOffset createdAt)
    {
        Id = id;
        LedgerId = ledgerId;
        Name = name;
        MatchPattern = matchPattern;
        CategoryId = categoryId;
        Priority = priority;
        IsActive = isActive;
        MatchCount = matchCount;
        ManualOverrideCount = manualOverrideCount;
        CreatedAt = createdAt;
    }

    public Guid Id { get; private set; }

    public Guid LedgerId { get; private set; }

    public string Name { get; private set; } = string.Empty;

    public string MatchPattern { get; private set; } = string.Empty;

    public Guid CategoryId { get; private set; }

    public int Priority { get; private set; }

    public bool IsActive { get; private set; }

    public int MatchCount { get; private set; }

    public int ManualOverrideCount { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public bool Matches(string description)
    {
        var normalizedDescription = TextNormalization.Normalize(description);
        var normalizedPattern = TextNormalization.Normalize(MatchPattern);
        return normalizedPattern.Length > 0
            && normalizedDescription.Contains(normalizedPattern, StringComparison.Ordinal);
    }

    public void SetActive(bool isActive) => IsActive = isActive;

    public void RecordMatch() => MatchCount++;

    public void RecordManualOverride() => ManualOverrideCount++;

    public static CategorizationRule Create(
        Guid ledgerId,
        string name,
        string matchPattern,
        Guid categoryId,
        int priority)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(matchPattern);
        var trimmedName = name.Trim();
        var trimmedPattern = matchPattern.Trim();

        if (trimmedName.Length > MaxNameLength)
        {
            throw new ArgumentException($"El nombre no puede superar {MaxNameLength} caracteres.", nameof(name));
        }

        if (trimmedPattern.Length > MaxPatternLength)
        {
            throw new ArgumentException($"El patron no puede superar {MaxPatternLength} caracteres.", nameof(matchPattern));
        }

        if (priority < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(priority), "La prioridad no puede ser negativa.");
        }

        return new CategorizationRule(
            Guid.NewGuid(),
            ledgerId,
            trimmedName,
            trimmedPattern,
            categoryId,
            priority,
            true,
            0,
            0,
            DateTimeOffset.UtcNow);
    }
}
