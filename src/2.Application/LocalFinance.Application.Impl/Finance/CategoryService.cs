using LocalFinance.Application.Contracts.Finance;
using LocalFinance.Domain.Categories;
using LocalFinance.Domain.RepositoryContracts;
using LocalFinance.XCutting;

namespace LocalFinance.Application.Impl.Finance;

public sealed class CategoryService(
    ICategoryRepository categories,
    ILedgerRepository ledgers,
    IUnitOfWork unitOfWork) : ICategoryService
{
    public async Task<IReadOnlyList<CategoryDto>> ListAsync(CancellationToken cancellationToken)
    {
        var all = await categories.ListAsync(cancellationToken);
        return all
            .OrderBy(category => category.Name, StringComparer.OrdinalIgnoreCase)
            .Select(ToDto)
            .ToArray();
    }

    public async Task<OperationResult<CategoryDto>> CreateAsync(
        Guid ledgerId,
        string name,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return OperationResult<CategoryDto>.Failure("category_name_required", "El nombre de la categoria es obligatorio.");
        }

        var trimmed = name.Trim();
        if (trimmed.Length > Category.MaxNameLength)
        {
            return OperationResult<CategoryDto>.Failure("category_name_too_long", $"El nombre no puede superar {Category.MaxNameLength} caracteres.");
        }

        if (await ledgers.GetByIdAsync(ledgerId, cancellationToken) is null)
        {
            return OperationResult<CategoryDto>.Failure("ledger_not_found", "El ledger no existe.");
        }

        var existing = await categories.ListAsync(cancellationToken);
        if (existing.Any(category => category.LedgerId == ledgerId && string.Equals(category.Name, trimmed, StringComparison.OrdinalIgnoreCase)))
        {
            return OperationResult<CategoryDto>.Failure("category_name_duplicate", "Ya existe una categoria con ese nombre en el ledger.");
        }

        var newCategory = Category.Create(ledgerId, trimmed);
        await categories.AddAsync(newCategory, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return OperationResult<CategoryDto>.Success(ToDto(newCategory));
    }

    private static CategoryDto ToDto(Category category) =>
        new(category.Id, category.LedgerId, category.Name);
}
