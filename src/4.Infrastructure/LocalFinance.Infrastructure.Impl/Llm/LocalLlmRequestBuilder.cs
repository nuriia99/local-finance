using System.Text.Json;

using LocalFinance.Application.Contracts.Suggestions;

namespace LocalFinance.Infrastructure.Impl.Llm;

internal static class LocalLlmRequestBuilder
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public static string Build(
        string model,
        string systemPrompt,
        CategorySuggestionRequest request)
    {
        var payload = new
        {
            model,
            temperature = 0.1,
            messages = new[]
            {
                new { role = "system", content = systemPrompt },
                new { role = "user", content = JsonSerializer.Serialize(request, JsonOptions) }
            }
        };
        return JsonSerializer.Serialize(payload, JsonOptions);
    }
}
