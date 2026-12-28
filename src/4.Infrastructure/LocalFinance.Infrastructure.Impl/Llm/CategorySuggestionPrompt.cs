using System.Reflection;

namespace LocalFinance.Infrastructure.Impl.Llm;

internal static class CategorySuggestionPrompt
{
    private const string ResourceName =
        "LocalFinance.Infrastructure.Impl.Llm.Prompts.category-suggestion-system-prompt.md";

    public static string Load()
    {
        var assembly = typeof(CategorySuggestionPrompt).Assembly;
        using var stream = assembly.GetManifestResourceStream(ResourceName)
            ?? throw new InvalidOperationException($"No se encontro el recurso embebido {ResourceName}.");
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }
}
