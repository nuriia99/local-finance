using FluentAssertions;

using LocalFinance.Application.Contracts.Pdf;
using LocalFinance.Application.Impl.Pdf;

using Xunit;

namespace LocalFinance.Application.Tests;

public sealed class AutomaticStatementExtractorTests
{
    [Fact]
    public void Should_extract_rows_from_generic_table_layout()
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
                        Word("Fecha", 50, 700), Word("Concepto", 150, 700), Word("Importe", 350, 700), Word("Saldo", 450, 700),
                        Word("01/12/2026", 50, 680), Word("Supermercado", 150, 680), Word("-12,34", 350, 680), Word("1.234,56", 450, 680),
                        Word("2026-12-02", 50, 660), Word("Nomina", 150, 660), Word("2.000,00", 350, 660), Word("3.234,56", 450, 660)
                    ])
            ]);

        var result = new AutomaticStatementExtractor().Extract(response);

        result.IsSuccess.Should().BeTrue();
        result.Value!.Should().HaveCount(2);
        result.Value![0].Date.Should().Be(new DateOnly(2026, 12, 1));
        result.Value[0].Description.Should().Be("Supermercado");
        result.Value[0].AmountCents.Should().Be(-1234);
        result.Value[0].BalanceCents.Should().Be(123456);
        result.Value[1].Date.Should().Be(new DateOnly(2026, 12, 2));
        result.Value[1].Description.Should().Be("Nomina");
        result.Value[1].AmountCents.Should().Be(200000);
        result.Value[1].BalanceCents.Should().Be(323456);
    }

    [Fact]
    public void Should_fail_when_pdf_has_no_rows()
    {
        var response = new PdfWorkerResponseDto(
            1,
            "ok",
            null,
            [new PdfWorkerPageDto(1, 600, 800, [Word("Extracto", 50, 700)])]);

        var result = new AutomaticStatementExtractor().Extract(response);

        result.Error!.Code.Should().Be("pdf_no_transactions");
    }

    private static PdfWorkerWordDto Word(string text, double x, double y) =>
        new(text, x, y, text.Length * 5, 10);
}
