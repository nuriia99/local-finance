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
    public void Should_extract_rows_with_varied_date_and_amount_formats()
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
                        Word("Fecha", 50, 700), Word("Detalle", 150, 700), Word("Importe", 350, 700), Word("Saldo", 450, 700),
                        Word("03.12.2026", 50, 680), Word("Compra", 150, 680), Word("(12,34)", 350, 680), Word("1.000,00", 450, 680),
                        Word("4-12-26", 50, 660), Word("Cafe", 150, 660), Word("12,34-", 350, 660),
                        Word("2026/12/05", 50, 640), Word("Nomina", 150, 640), Word("2.000,00 EUR", 350, 640),
                        Word("06", 50, 620), Word("DIC", 70, 620), Word("2026", 95, 620), Word("Devolucion", 150, 620), Word("15,50", 350, 620), Word("1.000,01", 450, 620)
                    ])
            ]);

        var result = new AutomaticStatementExtractor().Extract(response);

        result.IsSuccess.Should().BeTrue();
        result.Value!.Should().HaveCount(4);
        result.Value![0].Date.Should().Be(new DateOnly(2026, 12, 3));
        result.Value[0].AmountCents.Should().Be(-1234);
        result.Value[0].BalanceCents.Should().Be(100000);
        result.Value[1].Date.Should().Be(new DateOnly(2026, 12, 4));
        result.Value[1].AmountCents.Should().Be(-1234);
        result.Value[2].Date.Should().Be(new DateOnly(2026, 12, 5));
        result.Value[2].AmountCents.Should().Be(200000);
        result.Value[3].Date.Should().Be(new DateOnly(2026, 12, 6));
        result.Value[3].Description.Should().Be("Devolucion");
        result.Value[3].AmountCents.Should().Be(1550);
        result.Value[3].BalanceCents.Should().Be(100001);
    }

    [Fact]
    public void Should_use_concept_column_when_there_are_two_date_columns()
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
                        Word("Fecha", 50, 700), Word("valor", 80, 700), Word("Descripcion", 160, 700), Word("Monto", 350, 700), Word("Balance", 450, 700),
                        Word("01/12/2026", 50, 680), Word("02/12/2026", 90, 680), Word("Compra tarjeta", 160, 680), Word("-12,34", 350, 680), Word("500,00", 450, 680)
                    ])
            ]);

        var result = new AutomaticStatementExtractor().Extract(response);

        var row = result.Value.Should().ContainSingle().Subject;
        row.Date.Should().Be(new DateOnly(2026, 12, 1));
        row.Description.Should().Be("Compra tarjeta");
        row.AmountCents.Should().Be(-1234);
        row.BalanceCents.Should().Be(50000);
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
