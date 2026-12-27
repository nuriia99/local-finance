namespace LocalFinance.Domain.Recurring;

public enum RecurringPlanKind
{
    Expense,
    Income,
    Transfer
}

public enum RecurringCadence
{
    Monthly
}

public sealed class RecurringPlan
{
    public const int MaxNameLength = 120;

    private RecurringPlan()
    {
    }

    private RecurringPlan(
        Guid id,
        Guid ledgerId,
        RecurringPlanKind kind,
        string name,
        long amountCents,
        RecurringCadence cadence,
        int dayOfMonth,
        DateOnly nextDueDate,
        Guid? fromAccountId,
        Guid? toAccountId,
        Guid? categoryId,
        bool isJointContribution,
        bool isActive,
        DateOnly startDate,
        DateOnly? endDate,
        DateTimeOffset createdAt)
    {
        Id = id;
        LedgerId = ledgerId;
        Kind = kind;
        Name = name;
        AmountCents = amountCents;
        Cadence = cadence;
        DayOfMonth = dayOfMonth;
        NextDueDate = nextDueDate;
        FromAccountId = fromAccountId;
        ToAccountId = toAccountId;
        CategoryId = categoryId;
        IsJointContribution = isJointContribution;
        IsActive = isActive;
        StartDate = startDate;
        EndDate = endDate;
        CreatedAt = createdAt;
    }

    public Guid Id { get; private set; }

    public Guid LedgerId { get; private set; }

    public RecurringPlanKind Kind { get; private set; }

    public string Name { get; private set; } = string.Empty;

    public long AmountCents { get; private set; }

    public RecurringCadence Cadence { get; private set; }

    public int DayOfMonth { get; private set; }

    public DateOnly NextDueDate { get; private set; }

    public Guid? FromAccountId { get; private set; }

    public Guid? ToAccountId { get; private set; }

    public Guid? CategoryId { get; private set; }

    public bool IsJointContribution { get; private set; }

    public bool IsActive { get; private set; }

    public DateOnly StartDate { get; private set; }

    public DateOnly? EndDate { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public void SetActive(bool isActive) => IsActive = isActive;

    public static RecurringPlan Create(
        Guid ledgerId,
        RecurringPlanKind kind,
        string name,
        long amountCents,
        int dayOfMonth,
        DateOnly nextDueDate,
        DateOnly startDate,
        Guid? fromAccountId,
        Guid? toAccountId,
        Guid? categoryId,
        bool isJointContribution,
        DateOnly? endDate = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        var trimmed = name.Trim();
        if (trimmed.Length > MaxNameLength)
        {
            throw new ArgumentException($"El nombre no puede superar {MaxNameLength} caracteres.", nameof(name));
        }

        if (amountCents <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(amountCents), "El importe debe ser mayor que cero.");
        }

        if (dayOfMonth is < 1 or > 31)
        {
            throw new ArgumentOutOfRangeException(nameof(dayOfMonth), "El dia del mes debe estar entre 1 y 31.");
        }

        return new RecurringPlan(
            Guid.NewGuid(),
            ledgerId,
            kind,
            trimmed,
            amountCents,
            RecurringCadence.Monthly,
            dayOfMonth,
            nextDueDate,
            fromAccountId,
            toAccountId,
            categoryId,
            isJointContribution,
            true,
            startDate,
            endDate,
            DateTimeOffset.UtcNow);
    }
}
