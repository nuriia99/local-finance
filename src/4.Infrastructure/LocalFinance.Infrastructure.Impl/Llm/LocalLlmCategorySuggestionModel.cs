using System.Net.Http;
using System.Text;
using System.Text.Json;

using LocalFinance.Application.Contracts.Suggestions;
using LocalFinance.XCutting;

using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace LocalFinance.Infrastructure.Impl.Llm;

public sealed class LocalLlmCategorySuggestionModel(
    IOptions<LocalLlmOptions> options,
    ILogger<LocalLlmCategorySuggestionModel> logger) : ICategorySuggestionModel
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private static readonly HttpClient Client = new() { Timeout = TimeSpan.FromSeconds(60) };
    private const string SystemPrompt =
        """
        Eres un asistente local de finanzas personales. Recibes una lista JSON de movimientos con ledgerId, transactionId, fecha, concepto e importe en centimos negativos.
        Propon categorias de gasto utiles en espanol, agrupando movimientos con conceptos o importes similares.
        Devuelve SOLO un array JSON con objetos: {"ledgerId":"guid","name":"nombre","reason":"motivo breve","transactionIds":["guid"]}.
        Usa solo transactionIds presentes en la entrada. No inventes movimientos. No mezcles ledgerId. Maximo 10 sugerencias.
        """;

    public async Task<OperationResult<IReadOnlyList<CategorySuggestionProposal>>> SuggestAsync(
        CategorySuggestionRequest request,
        CancellationToken cancellationToken)
    {
        var settings = options.Value;
        if (string.IsNullOrWhiteSpace(settings.Model)
            || !Uri.TryCreate(settings.Endpoint, UriKind.Absolute, out var endpoint))
        {
            return OperationResult<IReadOnlyList<CategorySuggestionProposal>>.Failure(
                "category_llm_not_configured",
                "El LLM local no esta configurado. Define LocalFinance:Llm:Model y el endpoint local.");
        }

        if (!endpoint.IsLoopback)
        {
            return OperationResult<IReadOnlyList<CategorySuggestionProposal>>.Failure(
                "category_llm_must_be_local",
                "El LLM de categorias debe ejecutarse en loopback; no se envian datos fuera del equipo.");
        }

        try
        {
            var payload = new
            {
                model = settings.Model,
                temperature = 0.1,
                messages = new[]
                {
                    new { role = "system", content = SystemPrompt },
                    new { role = "user", content = JsonSerializer.Serialize(request, JsonOptions) }
                }
            };

            using var content = new StringContent(
                JsonSerializer.Serialize(payload, JsonOptions),
                Encoding.UTF8,
                "application/json");
            using var response = await Client.PostAsync(endpoint, content, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                logger.LogWarning("Local LLM returned status {StatusCode}.", (int)response.StatusCode);
                return OperationResult<IReadOnlyList<CategorySuggestionProposal>>.Failure(
                    "category_llm_failed",
                    "El LLM local no respondio correctamente.");
            }

            var body = await response.Content.ReadAsStringAsync(cancellationToken);
            var text = ExtractMessageContent(body);
            var json = ExtractJsonArray(text);
            var proposals = JsonSerializer.Deserialize<List<CategorySuggestionProposal>>(json, JsonOptions) ?? [];
            return OperationResult<IReadOnlyList<CategorySuggestionProposal>>.Success(proposals);
        }
        catch (OperationCanceledException)
        {
            return OperationResult<IReadOnlyList<CategorySuggestionProposal>>.Failure(
                "category_llm_timeout",
                "El LLM local tardo demasiado.");
        }
        catch (Exception exception)
        {
            logger.LogWarning("Local LLM call failed: {ErrorType}", exception.GetType().Name);
            return OperationResult<IReadOnlyList<CategorySuggestionProposal>>.Failure(
                "category_llm_failed",
                "No se pudo contactar con el LLM local.");
        }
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
