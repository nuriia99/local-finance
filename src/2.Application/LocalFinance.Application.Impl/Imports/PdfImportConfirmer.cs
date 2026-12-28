using LocalFinance.Application.Contracts.Pdf;
using LocalFinance.Application.Contracts.Storage;
using LocalFinance.Application.Impl.Rules;
using LocalFinance.Domain.Imports;
using LocalFinance.Domain.RepositoryContracts;
using LocalFinance.Domain.Transactions;
using LocalFinance.XCutting;

namespace LocalFinance.Application.Impl.Imports;

public sealed class PdfImportConfirmer(
    ImportPreviewStore previewStore,
    IImportBatchRepository importBatches,
    ITransactionRepository transactions,
    IUnitOfWork unitOfWork,
    ICategorizationRuleRepository rules,
    CategorizationRuleApplier ruleApplier,
    IStorageLimitService storageLimit)
{
    public async Task<OperationResult> ConfirmAsync(
        Guid previewId,
        IReadOnlyList<ExtractedTransactionDto> rows,
        CancellationToken cancellationToken)
    {
        var rowError = PdfImportRowValidator.Validate(rows);
        if (rowError is not null)
        {
            return OperationResult.Failure(rowError);
        }

        var storageResult = await storageLimit.EnsureImportOrBackupAllowedAsync(cancellationToken);
        if (storageResult.IsFailure)
        {
            return storageResult;
        }

        if (!previewStore.TryTake(previewId, out var preview))
        {
            return OperationResult.Failure("import_preview_not_found", "La previsualizacion ha caducado. Vuelve a subir el PDF.");
        }

        var batch = ImportBatch.CreateCompleted(
            preview.LedgerId,
            preview.AccountId,
            preview.InstitutionId,
            preview.SourceSha256,
            rows.Count,
            DateTimeOffset.UtcNow);

        var importedTransactions = rows
            .Select(row => Transaction.CreateImported(
                preview.LedgerId,
                preview.AccountId,
                row.Date,
                Truncate(row.Description, Transaction.MaxDescriptionLength),
                row.AmountCents,
                batch.Id))
            .ToArray();

        await ApplyRulesAsync(preview.LedgerId, importedTransactions, cancellationToken);

        await importBatches.AddAsync(batch, cancellationToken);
        await transactions.AddRangeAsync(importedTransactions, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return OperationResult.Success();
    }

    private async Task ApplyRulesAsync(
        Guid ledgerId,
        IReadOnlyList<Transaction> importedTransactions,
        CancellationToken cancellationToken)
    {
        var activeRules = (await rules.ListAsync(cancellationToken))
            .Where(rule => rule.LedgerId == ledgerId && rule.IsActive)
            .ToArray();
        if (activeRules.Length > 0)
        {
            await ruleApplier.ApplyAsync(importedTransactions, activeRules, cancellationToken);
        }
    }

    private static string Truncate(string value, int maxLength)
    {
        var trimmed = string.IsNullOrWhiteSpace(value) ? "Movimiento" : value.Trim();
        return trimmed.Length <= maxLength ? trimmed : trimmed[..maxLength];
    }
}
