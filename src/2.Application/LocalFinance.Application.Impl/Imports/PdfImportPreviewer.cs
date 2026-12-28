using System.Security.Cryptography;
using System.Text;

using LocalFinance.Application.Contracts.Imports;
using LocalFinance.Application.Contracts.Pdf;
using LocalFinance.Application.Contracts.Storage;
using LocalFinance.Application.Impl.Pdf;
using LocalFinance.Domain.RepositoryContracts;
using LocalFinance.XCutting;

namespace LocalFinance.Application.Impl.Imports;

public sealed class PdfImportPreviewer(
    IAccountRepository accounts,
    IInstitutionRepository institutions,
    IImportBatchRepository importBatches,
    IPdfLayoutExtractor layoutExtractor,
    IPdfStatementExtractor statementExtractor,
    ImportPreviewStore previewStore,
    IStorageLimitService storageLimit)
{
    private const int MaxPdfBytes = 20 * 1024 * 1024;

    public async Task<OperationResult<PdfImportPreviewDto>> PreviewAsync(
        Guid accountId,
        string fileName,
        byte[] pdfBytes,
        CancellationToken cancellationToken)
    {
        var fileError = ValidateFile(fileName, pdfBytes);
        if (fileError is not null)
        {
            return OperationResult<PdfImportPreviewDto>.Failure(fileError);
        }

        var storageResult = await storageLimit.EnsureImportOrBackupAllowedAsync(cancellationToken);
        if (storageResult.IsFailure)
        {
            return OperationResult<PdfImportPreviewDto>.Failure(storageResult.Error!);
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

        var extractionResult = await ExtractAsync(pdfBytes, institution.Name, cancellationToken);
        if (extractionResult.IsFailure)
        {
            return OperationResult<PdfImportPreviewDto>.Failure(extractionResult.Error!);
        }

        var extraction = extractionResult.Value!;
        var rows = extraction.Rows;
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
            rows,
            extraction.InstitutionWarning));
    }

    private async Task<OperationResult<PdfPreviewExtraction>> ExtractAsync(
        byte[] pdfBytes,
        string institutionName,
        CancellationToken cancellationToken)
    {
        var layoutResult = await layoutExtractor.ExtractAsync(pdfBytes, cancellationToken);
        if (layoutResult.IsFailure)
        {
            return OperationResult<PdfPreviewExtraction>.Failure(layoutResult.Error!);
        }

        var extractionResult = statementExtractor.Extract(layoutResult.Value!);
        if (extractionResult.IsFailure)
        {
            return OperationResult<PdfPreviewExtraction>.Failure(extractionResult.Error!);
        }

        var rows = extractionResult.Value!
            .Where(row => row.AmountCents != 0)
            .ToArray();
        if (rows.Length == 0)
        {
            return OperationResult<PdfPreviewExtraction>.Failure("pdf_no_transactions", "No se han detectado movimientos en el PDF.");
        }

        return OperationResult<PdfPreviewExtraction>.Success(new PdfPreviewExtraction(
            rows,
            PdfInstitutionMatcher.BuildWarning(layoutResult.Value!, institutionName)));
    }

    private static OperationError? ValidateFile(string fileName, byte[] pdfBytes)
    {
        if (string.IsNullOrWhiteSpace(fileName))
        {
            return new OperationError("pdf_file_required", "Selecciona un PDF.");
        }

        if (pdfBytes.Length == 0 || pdfBytes.Length > MaxPdfBytes)
        {
            return new OperationError("pdf_size_invalid", "El PDF esta vacio o supera el tamano permitido.");
        }

        return HasPdfHeader(pdfBytes)
            ? null
            : new OperationError("pdf_format_invalid", "El archivo no es un PDF valido.");
    }

    private static bool HasPdfHeader(byte[] bytes)
    {
        var header = Encoding.ASCII.GetBytes("%PDF-");
        return bytes.Length >= header.Length && bytes.AsSpan(0, header.Length).SequenceEqual(header);
    }
}
