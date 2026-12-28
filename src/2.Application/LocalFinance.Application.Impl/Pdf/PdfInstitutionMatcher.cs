using LocalFinance.Application.Contracts.Pdf;
using LocalFinance.Domain.Text;

namespace LocalFinance.Application.Impl.Pdf;

public static class PdfInstitutionMatcher
{
    public static string? BuildWarning(PdfWorkerResponseDto response, string institutionName)
    {
        if (response.Pages is null || response.Pages.Count == 0)
        {
            return BuildMissingWarning(institutionName);
        }

        var institutionTokens = TextNormalization.SignificantTokens(institutionName);
        if (institutionTokens.Count == 0)
        {
            return null;
        }

        var pageText = string.Join(
            ' ',
            response.Pages.SelectMany(page => page.Words).Select(word => word.Text));
        var pageTokens = TextNormalization.SignificantTokens(pageText).ToHashSet(StringComparer.Ordinal);
        return institutionTokens.All(pageTokens.Contains)
            ? null
            : BuildMissingWarning(institutionName);
    }

    private static string BuildMissingWarning(string institutionName) =>
        $"No se ha encontrado el nombre de la institucion \"{institutionName}\" en el PDF. Revisa que el extracto corresponda a la institucion seleccionada.";
}
