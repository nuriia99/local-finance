using LocalFinance.Domain.Accounts;
using LocalFinance.Domain.Transactions;
using LocalFinance.XCutting;

namespace LocalFinance.Application.Contracts.Finance;

public sealed record InstitutionDto(Guid Id, Guid LedgerId, string Name);

public sealed record AccountDto(
    Guid Id,
    Guid LedgerId,
    Guid? InstitutionId,
    string Name,
    AccountType Type,
    long OpeningBalanceCents);

public sealed record CategoryDto(Guid Id, Guid LedgerId, string Name);

public sealed record TransactionDto(
    Guid Id,
    Guid LedgerId,
    Guid AccountId,
    DateOnly Date,
    string Description,
    long AmountCents,
    TransactionKind Kind,
    Guid? CategoryId,
    Guid? TransferGroupId,
    TransferKind? TransferKind);

public interface IInstitutionService
{
    Task<IReadOnlyList<InstitutionDto>> ListAsync(CancellationToken cancellationToken);

    Task<OperationResult<InstitutionDto>> CreateAsync(Guid ledgerId, string name, CancellationToken cancellationToken);
}

public interface IAccountService
{
    Task<IReadOnlyList<AccountDto>> ListAsync(CancellationToken cancellationToken);

    Task<OperationResult<AccountDto>> CreateAsync(
        Guid ledgerId,
        Guid? institutionId,
        string name,
        AccountType type,
        long openingBalanceCents,
        CancellationToken cancellationToken);
}

public interface ICategoryService
{
    Task<IReadOnlyList<CategoryDto>> ListAsync(CancellationToken cancellationToken);

    Task<OperationResult<CategoryDto>> CreateAsync(Guid ledgerId, string name, CancellationToken cancellationToken);
}

public interface ITransactionService
{
    Task<IReadOnlyList<TransactionDto>> ListAsync(CancellationToken cancellationToken);

    Task<OperationResult<TransactionDto>> AddExpenseAsync(
        Guid accountId,
        Guid? categoryId,
        DateOnly date,
        string description,
        long amountCents,
        CancellationToken cancellationToken);

    Task<OperationResult<TransactionDto>> AddIncomeAsync(
        Guid accountId,
        Guid? categoryId,
        DateOnly date,
        string description,
        long amountCents,
        CancellationToken cancellationToken);

    Task<OperationResult> AddTransferAsync(
        Guid fromAccountId,
        Guid toAccountId,
        TransferKind transferKind,
        DateOnly date,
        string description,
        long amountCents,
        CancellationToken cancellationToken);
}

public interface ITransactionCategoryService
{
    Task<OperationResult> AssignCategoryAsync(
        Guid transactionId,
        Guid? categoryId,
        CancellationToken cancellationToken);
}
