using FluentAssertions;

using LocalFinance.Application.Contracts.Finance;
using LocalFinance.Application.Contracts.Imports;
using LocalFinance.Application.Contracts.Pdf;
using LocalFinance.Domain.Accounts;
using LocalFinance.Presentation.WebApi.Controllers;
using LocalFinance.Presentation.WebApi.ViewModels;
using LocalFinance.XCutting;

using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;

using Xunit;

namespace LocalFinance.Presentation.Tests;

public sealed class ImportsControllerTests
{
    [Fact]
    public async Task Confirm_should_send_edited_rows_and_skip_removed_and_blank_rows()
    {
        var service = new PdfImportServiceStub();
        var controller = new ImportsController(service, new AccountServiceStub(), new InstitutionServiceStub())
        {
            TempData = new TempDataDictionary(new DefaultHttpContext(), new NullTempDataProvider())
        };
        var form = new ConfirmImportFormModel
        {
            PreviewId = Guid.NewGuid(),
            Rows =
            [
                new ImportRowFormModel
                {
                    Date = new DateOnly(2026, 12, 1),
                    Description = "Corregido",
                    Amount = "-12,34",
                    Balance = "100,00"
                },
                new ImportRowFormModel
                {
                    Date = new DateOnly(2026, 12, 2),
                    Description = "Quitar",
                    Amount = "20,00",
                    Remove = true
                },
                new ImportRowFormModel()
            ]
        };

        var result = await controller.Confirm(form, CancellationToken.None);

        result.Should().BeOfType<RedirectToActionResult>();
        var rows = service.LastRows.Should().ContainSingle().Subject;
        rows.Date.Should().Be(new DateOnly(2026, 12, 1));
        rows.Description.Should().Be("Corregido");
        rows.AmountCents.Should().Be(-1234);
        rows.BalanceCents.Should().Be(10000);
    }

    [Fact]
    public async Task Confirm_should_show_error_without_calling_service_when_row_is_invalid()
    {
        var service = new PdfImportServiceStub();
        var controller = new ImportsController(service, new AccountServiceStub(), new InstitutionServiceStub());
        var form = new ConfirmImportFormModel
        {
            PreviewId = Guid.NewGuid(),
            Rows =
            [
                new ImportRowFormModel
                {
                    Date = new DateOnly(2026, 12, 1),
                    Description = "Importe malo",
                    Amount = "abc"
                }
            ]
        };

        var result = await controller.Confirm(form, CancellationToken.None);

        var view = result.Should().BeOfType<ViewResult>().Subject;
        var model = view.Model.Should().BeOfType<ImportPreviewViewModel>().Subject;
        model.Error.Should().Contain("importe");
        service.ConfirmCalls.Should().Be(0);
    }

    private sealed class PdfImportServiceStub : IPdfImportService
    {
        public int ConfirmCalls { get; private set; }

        public IReadOnlyList<ExtractedTransactionDto> LastRows { get; private set; } = [];

        public Task<OperationResult<PdfImportPreviewDto>> PreviewAsync(
            Guid accountId,
            string fileName,
            byte[] pdfBytes,
            CancellationToken cancellationToken) =>
            Task.FromResult(OperationResult<PdfImportPreviewDto>.Failure("not_used", "No usado en el test."));

        public Task<OperationResult> ConfirmAsync(
            Guid previewId,
            IReadOnlyList<ExtractedTransactionDto> rows,
            CancellationToken cancellationToken)
        {
            ConfirmCalls++;
            LastRows = rows;
            return Task.FromResult(OperationResult.Success());
        }
    }

    private sealed class AccountServiceStub : IAccountService
    {
        public Task<IReadOnlyList<AccountDto>> ListAsync(CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<AccountDto>>([]);

        public Task<OperationResult<AccountDto>> CreateAsync(
            Guid ledgerId,
            Guid? institutionId,
            string name,
            AccountType type,
            long openingBalanceCents,
            CancellationToken cancellationToken) =>
            Task.FromResult(OperationResult<AccountDto>.Failure("not_used", "No usado en el test."));
    }

    private sealed class InstitutionServiceStub : IInstitutionService
    {
        public Task<IReadOnlyList<InstitutionDto>> ListAsync(CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<InstitutionDto>>([]);

        public Task<OperationResult<InstitutionDto>> CreateAsync(
            Guid ledgerId,
            string name,
            CancellationToken cancellationToken) =>
            Task.FromResult(OperationResult<InstitutionDto>.Failure("not_used", "No usado en el test."));
    }

    private sealed class NullTempDataProvider : ITempDataProvider
    {
        public IDictionary<string, object> LoadTempData(HttpContext context) => new Dictionary<string, object>();

        public void SaveTempData(HttpContext context, IDictionary<string, object> values)
        {
        }
    }
}
