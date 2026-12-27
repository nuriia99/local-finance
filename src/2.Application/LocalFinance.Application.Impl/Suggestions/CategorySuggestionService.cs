using LocalFinance.Application.Contracts.Finance;
using LocalFinance.Application.Contracts.Suggestions;
using LocalFinance.Application.Impl.Suggestions.Mappers;
using LocalFinance.XCutting;

namespace LocalFinance.Application.Impl.Suggestions;

public sealed class CategorySuggestionService(
    ICategorySuggestionModel suggestionModel,
    CategorySuggestionDataLoader dataLoader,
    CategorySuggestionAccepter accepter) : ICategorySuggestionService
{
    public async Task<OperationResult<IReadOnlyList<CategorySuggestionDto>>> ListAsync(
        DateOnly today,
        CancellationToken cancellationToken)
    {
        var data = await dataLoader.LoadAsync(today, cancellationToken);
        if (data.Candidates.Count == 0)
        {
            return OperationResult<IReadOnlyList<CategorySuggestionDto>>.Success([]);
        }

        var modelResult = await suggestionModel.SuggestAsync(
            CategorySuggestionRequestMapper.Map(data),
            cancellationToken);
        if (modelResult.IsFailure)
        {
            return OperationResult<IReadOnlyList<CategorySuggestionDto>>.Failure(modelResult.Error!);
        }

        return OperationResult<IReadOnlyList<CategorySuggestionDto>>.Success(
            CategorySuggestionResponseMapper.Map(data, modelResult.Value!));
    }

    public Task<OperationResult<CategoryDto>> AcceptAsync(
        Guid ledgerId,
        string name,
        IReadOnlyCollection<Guid> transactionIds,
        CancellationToken cancellationToken) =>
        accepter.AcceptAsync(ledgerId, name, transactionIds, cancellationToken);
}
