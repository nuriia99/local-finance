using LocalFinance.Application.Contracts.Recurring;
using LocalFinance.Domain.Accounts;
using LocalFinance.Domain.Ledgers;
using LocalFinance.Domain.Recurring;
using LocalFinance.Domain.RepositoryContracts;
using LocalFinance.XCutting;

namespace LocalFinance.Application.Impl.Recurring;

public sealed class RecurringPlanValidator(
    ILedgerRepository ledgers,
    IAccountRepository accounts,
    ICategoryRepository categories,
    IJointLedgerRepository jointLedgers)
{
    public async Task<OperationError?> ValidateAsync(
        CreateRecurringPlanRequest request,
        CancellationToken cancellationToken)
    {
        var basicError = ValidateBasic(request);
        if (basicError is not null)
        {
            return basicError;
        }

        var ledger = await ledgers.GetByIdAsync(request.LedgerId, cancellationToken);
        if (ledger is null)
        {
            return new OperationError("ledger_not_found", "El ledger no existe.");
        }

        if (request.FromAccountId is not { } fromAccountId)
        {
            return new OperationError("recurring_account_required", "El plan necesita una cuenta de origen.");
        }

        var fromAccount = await accounts.GetByIdAsync(fromAccountId, cancellationToken);
        if (fromAccount is null || fromAccount.LedgerId != request.LedgerId)
        {
            return new OperationError("recurring_account_invalid", "La cuenta de origen no pertenece al ledger del plan.");
        }

        return request.Kind switch
        {
            RecurringPlanKind.Transfer => await ValidateTransferAsync(request, ledger, fromAccount, cancellationToken),
            _ => await ValidateNormalPlanAsync(request, cancellationToken)
        };
    }

    private static OperationError? ValidateBasic(CreateRecurringPlanRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Name))
        {
            return new OperationError("recurring_name_required", "El nombre del plan es obligatorio.");
        }

        if (request.Name.Trim().Length > RecurringPlan.MaxNameLength)
        {
            return new OperationError("recurring_name_too_long", $"El nombre no puede superar {RecurringPlan.MaxNameLength} caracteres.");
        }

        if (request.AmountCents <= 0)
        {
            return new OperationError("recurring_amount_invalid", "El importe debe ser mayor que cero.");
        }

        if (request.DayOfMonth is < 1 or > 31)
        {
            return new OperationError("recurring_day_invalid", "El dia del mes debe estar entre 1 y 31.");
        }

        if (request.NextDueDate < request.StartDate)
        {
            return new OperationError("recurring_dates_invalid", "La proxima fecha no puede ser anterior al inicio del plan.");
        }

        if (request.IsJointContribution && request.Kind != RecurringPlanKind.Transfer)
        {
            return new OperationError("recurring_joint_contribution_invalid", "Una aportacion a conjunta debe ser un plan de transferencia.");
        }

        return null;
    }

    private async Task<OperationError?> ValidateNormalPlanAsync(
        CreateRecurringPlanRequest request,
        CancellationToken cancellationToken)
    {
        if (request.ToAccountId is not null)
        {
            return new OperationError("recurring_to_account_unexpected", "Solo las transferencias llevan cuenta de destino.");
        }

        if (request.CategoryId is not { } categoryId)
        {
            return null;
        }

        var category = await categories.GetByIdAsync(categoryId, cancellationToken);
        return category is null || category.LedgerId != request.LedgerId
            ? new OperationError("category_not_found", "La categoria no pertenece al ledger del plan.")
            : null;
    }

    private async Task<OperationError?> ValidateTransferAsync(
        CreateRecurringPlanRequest request,
        Ledger ledger,
        Account fromAccount,
        CancellationToken cancellationToken)
    {
        if (request.CategoryId is not null)
        {
            return new OperationError("recurring_transfer_category_invalid", "Las transferencias no llevan categoria.");
        }

        if (request.ToAccountId is not { } toAccountId)
        {
            return new OperationError("recurring_to_account_required", "La transferencia necesita una cuenta de destino.");
        }

        var toAccount = await accounts.GetByIdAsync(toAccountId, cancellationToken);
        if (toAccount is null)
        {
            return new OperationError("account_not_found", "La cuenta de destino no existe.");
        }

        if (toAccount.Id == fromAccount.Id)
        {
            return new OperationError("transfer_same_account", "La cuenta de origen y destino deben ser distintas.");
        }

        if (!request.IsJointContribution)
        {
            return toAccount.LedgerId == request.LedgerId
                ? null
                : new OperationError("internal_transfer_same_ledger", "Una transferencia interna debe mover dinero dentro del mismo ledger.");
        }

        var toLedger = await ledgers.GetByIdAsync(toAccount.LedgerId, cancellationToken);
        if (ledger.Kind != LedgerKind.Personal || toLedger?.Kind != LedgerKind.Joint)
        {
            return new OperationError("joint_contribution_invalid", "La aportacion debe salir de un ledger personal y entrar en una conjunta.");
        }

        if (ledger.OwnerProfileId is not { } ownerId
            || !await jointLedgers.IsMemberAsync(toLedger.Id, ownerId, cancellationToken))
        {
            return new OperationError("joint_member_invalid", "El titular de la cuenta personal no es miembro de la conjunta.");
        }

        return null;
    }
}
