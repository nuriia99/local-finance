namespace LocalFinance.Domain.Imports;

public enum ImportBatchStatus
{
    Completed
}

public sealed class ImportBatch
{
    private ImportBatch()
    {
    }

    private ImportBatch(
        Guid id,
        Guid ledgerId,
        Guid accountId,
        Guid institutionId,
        string sourceSha256,
        DateTimeOffset importedAt,
        ImportBatchStatus status,
        int extractedCount)
    {
        Id = id;
        LedgerId = ledgerId;
        AccountId = accountId;
        InstitutionId = institutionId;
        SourceSha256 = sourceSha256;
        ImportedAt = importedAt;
        Status = status;
        ExtractedCount = extractedCount;
    }

    public Guid Id { get; private set; }

    public Guid LedgerId { get; private set; }

    public Guid AccountId { get; private set; }

    public Guid InstitutionId { get; private set; }

    public string SourceSha256 { get; private set; } = string.Empty;

    public DateTimeOffset ImportedAt { get; private set; }

    public ImportBatchStatus Status { get; private set; }

    public int ExtractedCount { get; private set; }

    public static ImportBatch CreateCompleted(
        Guid ledgerId,
        Guid accountId,
        Guid institutionId,
        string sourceSha256,
        int extractedCount,
        DateTimeOffset importedAt)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sourceSha256);

        if (extractedCount <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(extractedCount), "El lote debe contener movimientos.");
        }

        return new ImportBatch(
            Guid.NewGuid(),
            ledgerId,
            accountId,
            institutionId,
            sourceSha256,
            importedAt,
            ImportBatchStatus.Completed,
            extractedCount);
    }
}
