using System.Text.Json;

using LocalFinance.Application.Contracts.Suggestions;

namespace LocalFinance.Infrastructure.Impl.Llm;

internal static class LocalLlmResponseParser
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public static IReadOnlyList<CategorySuggestionProposal> ParseProposals(string body)
    {
        var text = ExtractMessageContent(body);
        var json = ExtractJsonArray(text);
        return JsonSerializer.Deserialize<List<CategorySuggestionProposal>>(json, JsonOptions) ?? [];
    }

    private static string ExtractMessageContent(string body)
    {
        using var document = JsonDocument.Parse(body);
        if (!document.RootElement.TryGetProperty("choices", out var choices)
            || choices.ValueKind != JsonValueKind.Array
            || choices.GetArrayLength() == 0
            || !choices[0].TryGetProperty("message", out var message)
            || !message.TryGetProperty("content", out var content))
        {
            throw new InvalidDataException("Respuesta del LLM sin content.");
        }

        return content.GetString() ?? string.Empty;
    }

    private static string ExtractJsonArray(string text)
    {
        var start = text.IndexOf('[');
        var end = text.LastIndexOf(']');
        if (start < 0 || end <= start)
        {
            throw new InvalidDataException("Respuesta del LLM sin array JSON.");
        }

        return text[start..(end + 1)];
    }
}
