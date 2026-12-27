using LocalFinance.Domain.Ledgers;
using LocalFinance.Domain.RepositoryContracts;
using LocalFinance.Domain.Transactions;
using LocalFinance.XCutting;

namespace LocalFinance.Application.Impl.Finance;

public sealed class TransferValidator(
    IAccountRepository accounts,
    ILedgerRepository ledgers,
    IJointLedgerRepository jointLedgers)
{
    public async Task<OperationResult<TransferContext>> ValidateAsync(
        Guid fromAccountId,
        Guid toAccountId,
        TransferKind transferKind,
        CancellationToken cancellationToken)
    {
        if (fromAccountId == toAccountId)
        {
            return OperationResult<TransferContext>.Failure("transfer_same_account", "La cuenta de origen y destino deben ser distintas.");
        }

        var fromAccount = await accounts.GetByIdAsync(fromAccountId, cancellationToken);
        var toAccount = await accounts.GetByIdAsync(toAccountId, cancellationToken);
        if (fromAccount is null || toAccount is null)
        {
            return OperationResult<TransferContext>.Failure("account_not_found", "Una de las cuentas no existe.");
        }

        var fromLedger = await ledgers.GetByIdAsync(fromAccount.LedgerId, cancellationToken);
        var toLedger = await ledgers.GetByIdAsync(toAccount.LedgerId, cancellationToken);
        if (fromLedger is null || toLedger is null)
        {
            return OperationResult<TransferContext>.Failure("ledger_not_found", "El ledger de una cuenta no existe.");
        }

        var policyError = await ValidateTransferPolicyAsync(fromLedger, toLedger, transferKind, cancellationToken);
        return policyError is not null
            ? OperationResult<TransferContext>.Failure(policyError)
            : OperationResult<TransferContext>.Success(new TransferContext(fromAccount, toAccount, fromLedger, toLedger));
    }

    private async Task<OperationError?> ValidateTransferPolicyAsync(
        Domain.Ledgers.Ledger fromLedger,
        Domain.Ledgers.Ledger toLedger,
        TransferKind transferKind,
        CancellationToken cancellationToken)
    {
        if (transferKind != TransferKind.JointContribution)
        {
            return fromLedger.Id == toLedger.Id
                ? null
                : new OperationError("internal_transfer_same_ledger", "Una transferencia interna debe mover dinero dentro del mismo ledger.");
        }

        if (fromLedger.Kind != LedgerKind.Personal || toLedger.Kind != LedgerKind.Joint)
        {
            return new OperationError("joint_contribution_invalid", "La aportacion debe salir de un ledger personal y entrar en una conjunta.");
        }

        if (fromLedger.OwnerProfileId is not { } ownerId
            || !await jointLedgers.IsMemberAsync(toLedger.Id, ownerId, cancellationToken))
        {
            return new OperationError("joint_member_invalid", "El titular de la cuenta personal no es miembro de la conjunta.");
        }

        return null;
    }
}
