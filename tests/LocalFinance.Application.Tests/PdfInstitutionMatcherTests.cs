using FluentAssertions;

using LocalFinance.Application.Contracts.Pdf;
using LocalFinance.Application.Impl.Pdf;

using Xunit;

namespace LocalFinance.Application.Tests;

public sealed class PdfInstitutionMatcherTests
{
    [Fact]
    public void Should_match_institution_name_ignoring_case_and_accents()
    {
        var response = Response("Extracto", "Banco", "Prueba,", "S.A.");

        var warning = PdfInstitutionMatcher.BuildWarning(response, "banco prueba");

        warning.Should().BeNull();
    }

    [Fact]
    public void Should_warn_when_institution_name_is_not_in_pdf()
    {
        var response = Response("Extracto", "Supermercado", "Nomina");

        var warning = PdfInstitutionMatcher.BuildWarning(response, "Otra Entidad");

        warning.Should().Contain("Otra Entidad");
    }

    [Fact]
    public void Should_skip_warning_when_institution_name_has_no_significant_tokens()
    {
        var response = Response("Extracto");

        PdfInstitutionMatcher.BuildWarning(response, "Mi").Should().BeNull();
    }

    private static PdfWorkerResponseDto Response(params string[] texts) =>
        new(
            1,
            "ok",
            null,
            [
                new PdfWorkerPageDto(
                    1,
                    600,
                    800,
                    texts.Select((text, index) => new PdfWorkerWordDto(text, 50 + index * 30, 700, 25, 10)).ToArray())
            ]);
}
