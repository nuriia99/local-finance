using LocalFinance.Domain.Accounts;
using LocalFinance.Domain.Ledgers;
using LocalFinance.Domain.Profiles;
using LocalFinance.Domain.Transactions;

namespace LocalFinance.Application.Impl.Dashboard;

internal sealed class DashboardReportContext
{
    private DashboardReportContext()
    {
    }

    public required IReadOnlyList<Profile> SelectedProfiles { get; init; }

    public required IReadOnlyDictionary<Guid, Profile> ProfileMap { get; init; }

    public required IReadOnlyList<Ledger> Ledgers { get; init; }

    public required IReadOnlyList<Transaction> Transactions { get; init; }

    public required IReadOnlyDictionary<Guid, long> BalancesByLedger { get; init; }

    public required IReadOnlyDictionary<Guid, IReadOnlyList<Transaction>> TransactionsByLedger { get; init; }

    public required IReadOnlyDictionary<Guid, IReadOnlyList<JointMember>> MembersByLedger { get; init; }

    public required IReadOnlyDictionary<Guid, IReadOnlyList<JointShare>> SharesByLedger { get; init; }

    public required HashSet<Guid> SelectedProfileIds { get; init; }

    public required bool HasDemo { get; init; }

    public required DateOnly Today { get; init; }

    public static DashboardReportContext Create(
        IReadOnlyList<Profile> selectedProfiles,
        IReadOnlyDictionary<Guid, Profile> profileMap,
        IReadOnlyList<Ledger> ledgers,
        IReadOnlyList<Account> accounts,
        IReadOnlyList<Transaction> transactions,
        IReadOnlyList<JointMember> jointMembers,
        IReadOnlyList<JointShare> jointShares,
        DateOnly today)
    {
        var accountsByLedger = accounts
            .GroupBy(account => account.LedgerId)
            .ToDictionary(group => group.Key, group => (IReadOnlyList<Account>)group.ToArray());
        var transactionsByLedger = transactions
            .GroupBy(transaction => transaction.LedgerId)
            .ToDictionary(group => group.Key, group => (IReadOnlyList<Transaction>)group.ToArray());

        return new DashboardReportContext
        {
            SelectedProfiles = selectedProfiles,
            ProfileMap = profileMap,
            Ledgers = ledgers,
            Transactions = transactions,
            BalancesByLedger = ledgers.ToDictionary(
                ledger => ledger.Id,
                ledger => GetBalance(ledger.Id, accountsByLedger, transactionsByLedger)),
            TransactionsByLedger = transactionsByLedger,
            MembersByLedger = jointMembers
                .GroupBy(member => member.LedgerId)
                .ToDictionary(group => group.Key, group => (IReadOnlyList<JointMember>)group.ToArray()),
            SharesByLedger = jointShares
                .GroupBy(share => share.LedgerId)
                .ToDictionary(group => group.Key, group => (IReadOnlyList<JointShare>)group.ToArray()),
            SelectedProfileIds = selectedProfiles.Select(profile => profile.Id).ToHashSet(),
            HasDemo = selectedProfiles.Any(profile => profile.Kind == ProfileKind.Demo),
            Today = today
        };
    }

    private static long GetBalance(
        Guid ledgerId,
        IReadOnlyDictionary<Guid, IReadOnlyList<Account>> accountsByLedger,
        IReadOnlyDictionary<Guid, IReadOnlyList<Transaction>> transactionsByLedger)
    {
        var accounts = accountsByLedger.GetValueOrDefault(ledgerId) ?? Array.Empty<Account>();
        var transactions = transactionsByLedger.GetValueOrDefault(ledgerId) ?? Array.Empty<Transaction>();
        return accounts.Sum(account => account.OpeningBalanceCents)
            + transactions.Sum(transaction => transaction.AmountCents);
    }
}
