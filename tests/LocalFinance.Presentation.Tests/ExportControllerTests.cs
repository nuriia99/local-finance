using System.Text;

using FluentAssertions;

using LocalFinance.Application.Contracts.Export;
using LocalFinance.Presentation.WebApi.Controllers;
using LocalFinance.XCutting;

using Microsoft.AspNetCore.Mvc;

using Xunit;

namespace LocalFinance.Presentation.Tests;

public sealed class ExportControllerTests
{
    [Fact]
    public async Task Json_should_return_download_file()
    {
        var content = Encoding.UTF8.GetBytes("{}");
        var controller = new ExportController(new ExportServiceStub(
            OperationResult<ExportFileDto>.Success(new ExportFileDto("export.json", "application/json", content))));

        var result = await controller.Json(CancellationToken.None);

        var file = result.Should().BeOfType<FileContentResult>().Subject;
        file.ContentType.Should().Be("application/json");
        file.FileDownloadName.Should().Be("export.json");
        file.FileContents.Should().Equal(content);
    }

    private sealed class ExportServiceStub(OperationResult<ExportFileDto> result) : IExportService
    {
        public Task<OperationResult<ExportFileDto>> ExportJsonAsync(CancellationToken cancellationToken) =>
            Task.FromResult(result);

        public Task<OperationResult<ExportFileDto>> ExportTransactionsCsvAsync(CancellationToken cancellationToken) =>
            Task.FromResult(result);
    }
}
