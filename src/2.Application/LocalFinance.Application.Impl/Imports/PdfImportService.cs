using System.Security.Cryptography;
using System.Text;

using LocalFinance.Application.Contracts.Imports;
using LocalFinance.Application.Contracts.Pdf;
using LocalFinance.Application.Impl.Rules;
using LocalFinance.Domain.Imports;
using LocalFinance.Domain.RepositoryContracts;
using LocalFinance.Domain.Transactions;
using LocalFinance.XCutting;

namespace LocalFinance.Application.Impl.Imports;

public sealed class PdfImportService(
    IAccountRepository accounts,
    IInstitutionRepository institutions,
    IImportBatchRepository importBatches,
    ITransactionRepository transactions,
    IUnitOfWork unitOfWork,
    IPdfLayoutExtractor layoutExtractor,
    IPdfStatementExtractor statementExtractor,
    ImportPreviewStore previewStore,
    ICategorizationRuleRepository rules,
    CategorizationRuleApplier ruleApplier) : IPdfImportService
{
    private const int MaxPdfBytes = 20 * 1024 * 1024;
    private const int MaxImportRows = 5000;

    public async Task<OperationResult<PdfImportPreviewDto>> PreviewAsync(
        Guid accountId,
        string fileName,
        byte[] pdfBytes,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(fileName))
        {
            return OperationResult<PdfImportPreviewDto>.Failure("pdf_file_required", "Selecciona un PDF.");
        }

        if (pdfBytes.Length == 0 || pdfBytes.Length > MaxPdfBytes)
        {
            return OperationResult<PdfImportPreviewDto>.Failure("pdf_size_invalid", "El PDF esta vacio o supera el tamano permitido.");
        }

        if (!HasPdfHeader(pdfBytes))
        {
            return OperationResult<PdfImportPreviewDto>.Failure("pdf_format_invalid", "El archivo no es un PDF valido.");
        }

        var account = await accounts.GetByIdAsync(accountId, cancellationToken);
        if (account is null)
        {
            return OperationResult<PdfImportPreviewDto>.Failure("account_not_found", "La cuenta no existe.");
        }

        if (account.InstitutionId is not { } institutionId)
        {
            return OperationResult<PdfImportPreviewDto>.Failure("account_institution_required", "La cuenta debe tener una institucion asignada.");
        }

        var institution = await institutions.GetByIdAsync(institutionId, cancellationToken);
        if (institution is null || institution.LedgerId != account.LedgerId)
        {
            return OperationResult<PdfImportPreviewDto>.Failure("institution_not_found", "La institucion de la cuenta no existe.");
        }

        var sourceHash = Convert.ToHexString(SHA256.HashData(pdfBytes)).ToLowerInvariant();
        if (await importBatches.ExistsBySourceHashAsync(account.LedgerId, sourceHash, cancellationToken))
        {
            return OperationResult<PdfImportPreviewDto>.Failure("pdf_already_imported", "Este PDF ya se ha importado en este ledger.");
        }

        var layoutResult = await layoutExtractor.ExtractAsync(pdfBytes, cancellationToken);
        if (layoutResult.IsFailure)
        {
            return OperationResult<PdfImportPreviewDto>.Failure(layoutResult.Error!);
        }

        var extractionResult = statementExtractor.Extract(layoutResult.Value!);
        if (extractionResult.IsFailure)
        {
            return OperationResult<PdfImportPreviewDto>.Failure(extractionResult.Error!);
        }

        var rows = extractionResult.Value!
            .Where(row => row.AmountCents != 0)
            .ToArray();
        if (rows.Length == 0)
        {
            return OperationResult<PdfImportPreviewDto>.Failure("pdf_no_transactions", "No se han detectado movimientos en el PDF.");
        }

        var previewId = previewStore.Add(
            account.LedgerId,
            account.Id,
            account.Name,
            institution.Id,
            institution.Name,
            sourceHash,
            rows);

        return OperationResult<PdfImportPreviewDto>.Success(new PdfImportPreviewDto(
            previewId,
            account.LedgerId,
            account.Id,
            account.Name,
            institution.Id,
            institution.Name,
            sourceHash,
            rows));
    }

    public async Task<OperationResult> ConfirmAsync(
        Guid previewId,
        IReadOnlyList<ExtractedTransactionDto> rows,
        CancellationToken cancellationToken)
    {
        var rowError = ValidateRows(rows);
        if (rowError is not null)
        {
            return OperationResult.Failure(rowError);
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

        var activeRules = (await rules.ListAsync(cancellationToken))
            .Where(rule => rule.LedgerId == preview.LedgerId && rule.IsActive)
            .ToArray();
        if (activeRules.Length > 0)
        {
            await ruleApplier.ApplyAsync(importedTransactions, activeRules, cancellationToken);
        }

        await importBatches.AddAsync(batch, cancellationToken);
        await transactions.AddRangeAsync(importedTransactions, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return OperationResult.Success();
    }

    private static bool HasPdfHeader(byte[] bytes)
    {
        var header = Encoding.ASCII.GetBytes("%PDF-");
        return bytes.Length >= header.Length && bytes.AsSpan(0, header.Length).SequenceEqual(header);
    }

    private static OperationError? ValidateRows(IReadOnlyList<ExtractedTransactionDto>? rows)
    {
        if (rows is null || rows.Count == 0)
        {
            return new OperationError("import_rows_required", "La importacion necesita al menos un movimiento.");
        }

        if (rows.Count > MaxImportRows)
        {
            return new OperationError("import_rows_invalid", "La importacion tiene demasiados movimientos.");
        }

        foreach (var row in rows)
        {
            if (row.Date == default
                || string.IsNullOrWhiteSpace(row.Description)
                || row.AmountCents == 0)
            {
                return new OperationError("import_row_invalid", "Revisa las fechas, conceptos e importes antes de confirmar.");
            }
        }

        return null;
    }

    private static string Truncate(string value, int maxLength)
    {
        var trimmed = string.IsNullOrWhiteSpace(value) ? "Movimiento" : value.Trim();
        return trimmed.Length <= maxLength ? trimmed : trimmed[..maxLength];
    }
}
