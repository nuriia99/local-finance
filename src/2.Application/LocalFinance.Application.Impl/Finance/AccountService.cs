using LocalFinance.Application.Contracts.Finance;
using LocalFinance.Domain.Accounts;
using LocalFinance.Domain.RepositoryContracts;
using LocalFinance.XCutting;

namespace LocalFinance.Application.Impl.Finance;

public sealed class AccountService(
    IAccountRepository accounts,
    ILedgerRepository ledgers,
    IInstitutionRepository institutions,
    IUnitOfWork unitOfWork) : IAccountService
{
    public async Task<IReadOnlyList<AccountDto>> ListAsync(CancellationToken cancellationToken)
    {
        var all = await accounts.ListAsync(cancellationToken);
        return all
            .OrderBy(account => account.Name, StringComparer.OrdinalIgnoreCase)
            .Select(ToDto)
            .ToArray();
    }

    public async Task<OperationResult<AccountDto>> CreateAsync(
        Guid ledgerId,
        Guid? institutionId,
        string name,
        AccountType type,
        long openingBalanceCents,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return OperationResult<AccountDto>.Failure("account_name_required", "El nombre de la cuenta es obligatorio.");
        }

        var trimmed = name.Trim();
        if (trimmed.Length > Account.MaxNameLength)
        {
            return OperationResult<AccountDto>.Failure("account_name_too_long", $"El nombre no puede superar {Account.MaxNameLength} caracteres.");
        }

        if (await ledgers.GetByIdAsync(ledgerId, cancellationToken) is null)
        {
            return OperationResult<AccountDto>.Failure("ledger_not_found", "El ledger no existe.");
        }

        if (institutionId is { } institution)
        {
            var existingInstitution = await institutions.GetByIdAsync(institution, cancellationToken);
            if (existingInstitution is null || existingInstitution.LedgerId != ledgerId)
            {
                return OperationResult<AccountDto>.Failure("institution_not_found", "La institucion no existe en ese ledger.");
            }
        }

        var account = Account.Create(ledgerId, institutionId, trimmed, type, openingBalanceCents);
        await accounts.AddAsync(account, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return OperationResult<AccountDto>.Success(ToDto(account));
    }

    private static AccountDto ToDto(Account account) =>
        new(account.Id, account.LedgerId, account.InstitutionId, account.Name, account.Type, account.OpeningBalanceCents);
}
