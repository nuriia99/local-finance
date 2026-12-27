using LocalFinance.XCutting;

namespace LocalFinance.Application.Contracts.Suggestions;

public interface ICategorySuggestionModel
{
    Task<OperationResult<IReadOnlyList<CategorySuggestionProposal>>> SuggestAsync(
        CategorySuggestionRequest request,
        CancellationToken cancellationToken);
}
