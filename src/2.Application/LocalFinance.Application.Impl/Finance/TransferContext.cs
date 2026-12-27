using LocalFinance.Domain.Accounts;
using LocalFinance.Domain.Ledgers;

namespace LocalFinance.Application.Impl.Finance;

public sealed record TransferContext(
    Account FromAccount,
    Account ToAccount,
    Ledger FromLedger,
    Ledger ToLedger);
