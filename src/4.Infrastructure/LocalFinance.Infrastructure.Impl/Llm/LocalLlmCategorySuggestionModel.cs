using System.Net.Http;
using System.Text;

using LocalFinance.Application.Contracts.Suggestions;
using LocalFinance.XCutting;

using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace LocalFinance.Infrastructure.Impl.Llm;

public sealed class LocalLlmCategorySuggestionModel(
    IOptions<LocalLlmOptions> options,
    ILogger<LocalLlmCategorySuggestionModel> logger) : ICategorySuggestionModel
{
    private static readonly HttpClient Client = new() { Timeout = TimeSpan.FromSeconds(60) };
    private static readonly string SystemPrompt = CategorySuggestionPrompt.Load();

    public async Task<OperationResult<IReadOnlyList<CategorySuggestionProposal>>> SuggestAsync(
        CategorySuggestionRequest request,
        CancellationToken cancellationToken)
    {
        var settings = options.Value;
        var endpointError = ValidateSettings(settings, out var endpoint);
        if (endpointError is not null)
        {
            return OperationResult<IReadOnlyList<CategorySuggestionProposal>>.Failure(endpointError);
        }

        try
        {
            using var content = new StringContent(
                LocalLlmRequestBuilder.Build(settings.Model, SystemPrompt, request),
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
            return OperationResult<IReadOnlyList<CategorySuggestionProposal>>.Success(
                LocalLlmResponseParser.ParseProposals(body));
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

    private static OperationError? ValidateSettings(
        LocalLlmOptions settings,
        out Uri endpoint)
    {
        endpoint = null!;
        if (string.IsNullOrWhiteSpace(settings.Model)
            || !Uri.TryCreate(settings.Endpoint, UriKind.Absolute, out var parsedEndpoint))
        {
            return new OperationError(
                "category_llm_not_configured",
                "El LLM local no esta configurado. Define LocalFinance:Llm:Model y el endpoint local.");
        }

        if (!parsedEndpoint.IsLoopback)
        {
            return new OperationError(
                "category_llm_must_be_local",
                "El LLM de categorias debe ejecutarse en loopback; no se envian datos fuera del equipo.");
        }

        endpoint = parsedEndpoint;
        return null;
    }
}
