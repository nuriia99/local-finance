namespace LocalFinance.Domain.Transactions;

public enum TransactionKind
{
    Normal,
    Transfer
}

public enum TransferKind
{
    Internal,
    JointContribution
}

public enum CategorySource
{
    None,
    Manual,
    Rule
}

public sealed class Transaction
{
    public const int MaxDescriptionLength = 200;

    private Transaction()
    {
    }

    private Transaction(
        Guid id,
        Guid ledgerId,
        Guid accountId,
        DateOnly date,
        string description,
        long amountCents,
        Guid? categoryId,
        TransactionKind kind,
        Guid? transferGroupId,
        TransferKind? transferKind,
        Guid? importBatchId,
        DateTimeOffset createdAt)
    {
        Id = id;
        LedgerId = ledgerId;
        AccountId = accountId;
        Date = date;
        Description = description;
        AmountCents = amountCents;
        CategoryId = categoryId;
        CategorySource = categoryId.HasValue ? CategorySource.Manual : CategorySource.None;
        Kind = kind;
        TransferGroupId = transferGroupId;
        TransferKind = transferKind;
        ImportBatchId = importBatchId;
        CreatedAt = createdAt;
    }

    public Guid Id { get; private set; }

    public Guid LedgerId { get; private set; }

    public Guid AccountId { get; private set; }

    public DateOnly Date { get; private set; }

    public string Description { get; private set; } = string.Empty;

    public long AmountCents { get; private set; }

    public Guid? CategoryId { get; private set; }

    public CategorySource CategorySource { get; private set; }

    public Guid? AppliedRuleId { get; private set; }

    public TransactionKind Kind { get; private set; }

    public Guid? TransferGroupId { get; private set; }

    public TransferKind? TransferKind { get; private set; }

    public Guid? ImportBatchId { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public void AssignCategory(Guid? categoryId)
    {
        EnsureNormal();
        CategoryId = categoryId;
        CategorySource = categoryId.HasValue ? CategorySource.Manual : CategorySource.None;
        AppliedRuleId = null;
    }

    public void ApplyRuleCategory(Guid categoryId, Guid ruleId)
    {
        EnsureNormal();
        CategoryId = categoryId;
        CategorySource = CategorySource.Rule;
        AppliedRuleId = ruleId;
    }

    private void EnsureNormal()
    {
        if (Kind != TransactionKind.Normal)
        {
            throw new InvalidOperationException("Solo los movimientos normales pueden tener categoria.");
        }
    }

    public static Transaction CreateExpense(
        Guid ledgerId,
        Guid accountId,
        DateOnly date,
        string description,
        long amountCents,
        Guid? categoryId)
    {
        if (amountCents <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(amountCents), "El importe debe ser positivo.");
        }

        return CreateNormal(ledgerId, accountId, date, description, -amountCents, categoryId);
    }

    public static Transaction CreateIncome(
        Guid ledgerId,
        Guid accountId,
        DateOnly date,
        string description,
        long amountCents,
        Guid? categoryId = null)
    {
        if (amountCents <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(amountCents), "El importe debe ser positivo.");
        }

        return CreateNormal(ledgerId, accountId, date, description, amountCents, categoryId);
    }

    public static Transaction CreateTransferLeg(
        Guid ledgerId,
        Guid accountId,
        DateOnly date,
        string description,
        long signedAmountCents,
        Guid transferGroupId,
        TransferKind transferKind)
    {
        if (signedAmountCents == 0)
        {
            throw new ArgumentOutOfRangeException(nameof(signedAmountCents), "El importe no puede ser cero.");
        }

        return new Transaction(
            Guid.NewGuid(),
            ledgerId,
            accountId,
            date,
            NormalizeDescription(description),
            signedAmountCents,
            null,
            TransactionKind.Transfer,
            transferGroupId,
            transferKind,
            null,
            DateTimeOffset.UtcNow);
    }

    public static Transaction CreateImported(
        Guid ledgerId,
        Guid accountId,
        DateOnly date,
        string description,
        long amountCents,
        Guid importBatchId)
    {
        if (amountCents == 0)
        {
            throw new ArgumentOutOfRangeException(nameof(amountCents), "El importe no puede ser cero.");
        }

        return CreateNormal(ledgerId, accountId, date, description, amountCents, null, importBatchId);
    }

    private static Transaction CreateNormal(
        Guid ledgerId,
        Guid accountId,
        DateOnly date,
        string description,
        long signedAmountCents,
        Guid? categoryId,
        Guid? importBatchId = null)
    {
        return new Transaction(
            Guid.NewGuid(),
            ledgerId,
            accountId,
            date,
            NormalizeDescription(description),
            signedAmountCents,
            categoryId,
            TransactionKind.Normal,
            null,
            null,
            importBatchId,
            DateTimeOffset.UtcNow);
    }

    private static string NormalizeDescription(string description)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(description);
        var trimmed = description.Trim();

        if (trimmed.Length > MaxDescriptionLength)
        {
            throw new ArgumentException($"La descripcion no puede superar {MaxDescriptionLength} caracteres.", nameof(description));
        }

        return trimmed;
    }
}
