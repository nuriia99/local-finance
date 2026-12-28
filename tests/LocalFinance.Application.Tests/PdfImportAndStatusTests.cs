using System.Text;

using FluentAssertions;

using LocalFinance.Application.Contracts.Pdf;
using LocalFinance.Application.Contracts.Storage;
using LocalFinance.Application.Impl.Imports;
using LocalFinance.Application.Impl.Pdf;
using LocalFinance.Application.Impl.Rules;
using LocalFinance.Domain.Accounts;
using LocalFinance.Domain.Imports;
using LocalFinance.Domain.Institutions;
using LocalFinance.Domain.Ledgers;

using Xunit;

namespace LocalFinance.Application.Tests;

public sealed class PdfImportAndStatusTests
{
    [Fact]
    public async Task Preview_and_confirm_should_create_batch_and_transactions()
    {
        var store = new FakeStore();
        var ledger = Ledger.CreatePersonal(Guid.NewGuid());
        var institution = Institution.Create(ledger.Id, "Banco Prueba");
        var account = Account.Create(ledger.Id, institution.Id, "Cuenta", AccountType.Checking, 0);
        store.Ledgers.Add(ledger);
        store.Institutions.Add(institution);
        store.Accounts.Add(account);
        var service = BuildImportService(store);
        var pdf = Encoding.ASCII.GetBytes("%PDF-1.4 dummy");

        var preview = await service.PreviewAsync(account.Id, "extracto.pdf", pdf, CancellationToken.None);
        preview.IsSuccess.Should().BeTrue();
        preview.Value!.Transactions.Should().HaveCount(2);

        var confirm = await service.ConfirmAsync(preview.Value!.PreviewId, preview.Value.Transactions, CancellationToken.None);
        var duplicate = await service.PreviewAsync(account.Id, "extracto.pdf", pdf, CancellationToken.None);

        confirm.IsSuccess.Should().BeTrue();
        store.ImportBatches.Should().ContainSingle();
        store.Transactions.Should().HaveCount(2);
        store.Transactions.Should().OnlyContain(transaction => transaction.ImportBatchId == store.ImportBatches[0].Id);
        duplicate.Error!.Code.Should().Be("pdf_already_imported");
    }

    [Fact]
    public async Task Confirm_should_use_corrected_staging_rows()
    {
        var store = new FakeStore();
        var ledger = Ledger.CreatePersonal(Guid.NewGuid());
        var institution = Institution.Create(ledger.Id, "Banco Prueba");
        var account = Account.Create(ledger.Id, institution.Id, "Cuenta", AccountType.Checking, 0);
        store.Ledgers.Add(ledger);
        store.Institutions.Add(institution);
        store.Accounts.Add(account);
        var service = BuildImportService(store);
        var pdf = Encoding.ASCII.GetBytes("%PDF-1.4 dummy");
        var preview = await service.PreviewAsync(account.Id, "extracto.pdf", pdf, CancellationToken.None);
        var corrected = new ExtractedTransactionDto[]
        {
            new(new DateOnly(2026, 12, 1), "Supermercado corregido", -1500, 100000)
        };

        var confirm = await service.ConfirmAsync(preview.Value!.PreviewId, corrected, CancellationToken.None);

        confirm.IsSuccess.Should().BeTrue();
        store.ImportBatches.Should().ContainSingle(batch => batch.ExtractedCount == 1);
        var transaction = store.Transactions.Should().ContainSingle().Subject;
        transaction.Description.Should().Be("Supermercado corregido");
        transaction.AmountCents.Should().Be(-1500);
    }

    [Fact]
    public async Task Confirm_should_validate_rows_before_consuming_preview()
    {
        var store = new FakeStore();
        var ledger = Ledger.CreatePersonal(Guid.NewGuid());
        var institution = Institution.Create(ledger.Id, "Banco Prueba");
        var account = Account.Create(ledger.Id, institution.Id, "Cuenta", AccountType.Checking, 0);
        store.Ledgers.Add(ledger);
        store.Institutions.Add(institution);
        store.Accounts.Add(account);
        var service = BuildImportService(store);
        var pdf = Encoding.ASCII.GetBytes("%PDF-1.4 dummy");
        var preview = await service.PreviewAsync(account.Id, "extracto.pdf", pdf, CancellationToken.None);

        var empty = await service.ConfirmAsync(preview.Value!.PreviewId, [], CancellationToken.None);
        var zeroAmount = await service.ConfirmAsync(
            preview.Value.PreviewId,
            [new ExtractedTransactionDto(new DateOnly(2026, 12, 1), "Cero", 0, null)],
            CancellationToken.None);
        var valid = await service.ConfirmAsync(
            preview.Value.PreviewId,
            [new ExtractedTransactionDto(new DateOnly(2026, 12, 1), "Valido", -100, null)],
            CancellationToken.None);

        empty.Error!.Code.Should().Be("import_rows_required");
        zeroAmount.Error!.Code.Should().Be("import_row_invalid");
        valid.IsSuccess.Should().BeTrue();
    }

    [Fact]
    public async Task Confirm_should_apply_active_categorization_rules_to_imported_movements()
    {
        var store = new FakeStore();
        var ledger = Ledger.CreatePersonal(Guid.NewGuid());
        var institution = Institution.Create(ledger.Id, "Banco Prueba");
        var account = Account.Create(ledger.Id, institution.Id, "Cuenta", AccountType.Checking, 0);
        var category = LocalFinance.Domain.Categories.Category.Create(ledger.Id, "Compra comida");
        var rule = LocalFinance.Domain.Rules.CategorizationRule.Create(ledger.Id, "Supermercado", "supermercado", category.Id, 0);
        store.Ledgers.Add(ledger);
        store.Institutions.Add(institution);
        store.Accounts.Add(account);
        store.Categories.Add(category);
        store.Rules.Add(rule);
        var service = BuildImportService(store);
        var pdf = Encoding.ASCII.GetBytes("%PDF-1.4 dummy");

        var preview = await service.PreviewAsync(account.Id, "extracto.pdf", pdf, CancellationToken.None);
        var confirm = await service.ConfirmAsync(preview.Value!.PreviewId, preview.Value.Transactions, CancellationToken.None);

        confirm.IsSuccess.Should().BeTrue();
        var expense = store.Transactions.Should().ContainSingle(transaction => transaction.Description == "Supermercado").Subject;
        expense.CategoryId.Should().Be(category.Id);
        expense.CategorySource.Should().Be(LocalFinance.Domain.Transactions.CategorySource.Rule);
        rule.MatchCount.Should().Be(1);
        store.RuleMatchMetrics.Should().ContainSingle(metric => metric.RuleId == rule.Id && metric.Matched == 1);
    }

    [Fact]
    public async Task Update_status_should_mark_institutions_without_current_month_import_as_pending()
    {
        var store = new FakeStore();
        var ledger = Ledger.CreatePersonal(Guid.NewGuid());
        var updated = Institution.Create(ledger.Id, "Al dia");
        var pending = Institution.Create(ledger.Id, "Pendiente");
        store.Institutions.AddRange([updated, pending]);
        store.ImportBatches.Add(ImportBatch.CreateCompleted(
            ledger.Id,
            Guid.NewGuid(),
            updated.Id,
            "hash",
            1,
            new DateTimeOffset(2026, 12, 10, 10, 0, 0, TimeSpan.Zero)));
        var service = new UpdateStatusService(store, store);

        var status = await service.GetStatusAsync(new DateOnly(2026, 12, 27), CancellationToken.None);

        status.PendingInstitutions.Should().ContainSingle(institution => institution.InstitutionId == pending.Id);
        status.Institutions.Single(institution => institution.InstitutionId == updated.Id).IsPending.Should().BeFalse();
    }

    [Fact]
    public async Task Preview_should_warn_when_institution_name_is_not_in_pdf()
    {
        var store = new FakeStore();
        var ledger = Ledger.CreatePersonal(Guid.NewGuid());
        var institution = Institution.Create(ledger.Id, "Banco Prueba");
        var account = Account.Create(ledger.Id, institution.Id, "Cuenta", AccountType.Checking, 0);
        store.Ledgers.Add(ledger);
        store.Institutions.Add(institution);
        store.Accounts.Add(account);
        var service = BuildImportService(store);
        var pdf = Encoding.ASCII.GetBytes("%PDF-1.4 dummy");

        var preview = await service.PreviewAsync(account.Id, "extracto.pdf", pdf, CancellationToken.None);

        preview.IsSuccess.Should().BeTrue();
        preview.Value!.InstitutionWarning.Should().Contain("Banco Prueba");
    }

    [Fact]
    public async Task Preview_should_be_blocked_when_storage_limit_is_reached()
    {
        var store = new FakeStore();
        var ledger = Ledger.CreatePersonal(Guid.NewGuid());
        var institution = Institution.Create(ledger.Id, "Banco Prueba");
        var account = Account.Create(ledger.Id, institution.Id, "Cuenta", AccountType.Checking, 0);
        store.Ledgers.Add(ledger);
        store.Institutions.Add(institution);
        store.Accounts.Add(account);
        var service = BuildImportService(store, new StorageLimitServiceStub(blocked: true));
        var pdf = Encoding.ASCII.GetBytes("%PDF-1.4 dummy");

        var result = await service.PreviewAsync(account.Id, "extracto.pdf", pdf, CancellationToken.None);

        result.Error!.Code.Should().Be("storage_limit_exceeded");
    }

    private static PdfImportService BuildImportService(
        FakeStore store,
        IStorageLimitService? storageLimit = null)
    {
        var limit = storageLimit ?? new StorageLimitServiceStub();
        var previewStore = new ImportPreviewStore();
        var previewer = new PdfImportPreviewer(
            store,
            store,
            store,
            new StubLayoutExtractor(),
            new AutomaticStatementExtractor(),
            previewStore,
            limit);
        var confirmer = new PdfImportConfirmer(
            previewStore,
            store,
            store,
            store,
            store,
            new CategorizationRuleApplier(new RuleMatchRecorder(store)),
            limit);
        return new PdfImportService(previewer, confirmer);
    }

    private sealed class StorageLimitServiceStub(bool blocked = false) : IStorageLimitService
    {
        public Task<StorageUsageDto> GetUsageAsync(CancellationToken cancellationToken) =>
            Task.FromResult(new StorageUsageDto(
                blocked ? 5L * 1024 * 1024 * 1024 : 0,
                5L * 1024 * 1024 * 1024,
                blocked ? 100 : 0,
                blocked,
                blocked));

        public Task<LocalFinance.XCutting.OperationResult> EnsureImportOrBackupAllowedAsync(CancellationToken cancellationToken) =>
            Task.FromResult(blocked
                ? LocalFinance.XCutting.OperationResult.Failure("storage_limit_exceeded", "Limite alcanzado.")
                : LocalFinance.XCutting.OperationResult.Success());
    }

    private sealed class StubLayoutExtractor : IPdfLayoutExtractor
    {
        public Task<LocalFinance.XCutting.OperationResult<PdfWorkerResponseDto>> ExtractAsync(
            byte[] pdfBytes,
            CancellationToken cancellationToken)
        {
            var response = new PdfWorkerResponseDto(
                1,
                "ok",
                null,
                [
                    new PdfWorkerPageDto(
                        1,
                        600,
                        800,
                        [
                            new PdfWorkerWordDto("Fecha", 50, 700, 20, 10),
                            new PdfWorkerWordDto("Concepto", 150, 700, 20, 10),
                            new PdfWorkerWordDto("Importe", 350, 700, 20, 10),
                            new PdfWorkerWordDto("Saldo", 450, 700, 20, 10),
                            new PdfWorkerWordDto("01/12/2026", 50, 680, 20, 10),
                            new PdfWorkerWordDto("Supermercado", 150, 680, 40, 10),
                            new PdfWorkerWordDto("-12,34", 350, 680, 20, 10),
                            new PdfWorkerWordDto("1.234,56", 450, 680, 20, 10),
                            new PdfWorkerWordDto("02/12/2026", 50, 660, 20, 10),
                            new PdfWorkerWordDto("Nomina", 150, 660, 30, 10),
                            new PdfWorkerWordDto("2.000,00", 350, 660, 20, 10),
                            new PdfWorkerWordDto("3.234,56", 450, 660, 20, 10)
                        ])
                ]);
            return Task.FromResult(LocalFinance.XCutting.OperationResult<PdfWorkerResponseDto>.Success(response));
        }
    }
}
