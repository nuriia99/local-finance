using LocalFinance.Application.Contracts.Dashboard;
using LocalFinance.Domain.Accounts;
using LocalFinance.Domain.Ledgers;
using LocalFinance.Domain.Profiles;
using LocalFinance.Domain.Transactions;

namespace LocalFinance.Application.Impl.Dashboard;

internal static class DashboardReportCalculator
{
    public static DashboardDto Build(
        IReadOnlyList<Profile> selectedProfiles,
        IReadOnlyDictionary<Guid, Profile> profileMap,
        IReadOnlyList<Ledger> ledgers,
        IReadOnlyList<Account> accounts,
        IReadOnlyList<Transaction> transactions,
        IReadOnlyList<JointMember> jointMembers,
        IReadOnlyList<JointShare> jointShares,
        DateOnly today)
    {
        var selectedIds = selectedProfiles.Select(profile => profile.Id).ToHashSet();
        var hasDemo = selectedProfiles.Any(profile => profile.Kind == ProfileKind.Demo);

        var accountsByLedger = accounts
            .GroupBy(account => account.LedgerId)
            .ToDictionary(group => group.Key, group => (IReadOnlyList<Account>)group.ToArray());
        var transactionsByLedger = transactions
            .GroupBy(transaction => transaction.LedgerId)
            .ToDictionary(group => group.Key, group => (IReadOnlyList<Transaction>)group.ToArray());
        var membersByLedger = jointMembers
            .GroupBy(member => member.LedgerId)
            .ToDictionary(group => group.Key, group => (IReadOnlyList<JointMember>)group.ToArray());
        var sharesByLedger = jointShares
            .GroupBy(share => share.LedgerId)
            .ToDictionary(group => group.Key, group => (IReadOnlyList<JointShare>)group.ToArray());

        var balancesByLedger = ledgers.ToDictionary(
            ledger => ledger.Id,
            ledger => GetBalance(ledger.Id, accountsByLedger, transactionsByLedger));

        var personalLedgers = ledgers
            .Where(ledger => ledger.OwnerProfileId is { } ownerId
                && selectedIds.Contains(ownerId)
                && (hasDemo ? ledger.Kind == LedgerKind.Demo : ledger.Kind == LedgerKind.Personal))
            .ToArray();
        var personalLedgerIds = personalLedgers.Select(ledger => ledger.Id).ToHashSet();
        var personalBalance = personalLedgers.Sum(ledger => balancesByLedger.GetValueOrDefault(ledger.Id));
        var personalExpenses = transactions
            .Where(transaction => personalLedgerIds.Contains(transaction.LedgerId)
                && IsCurrentMonthExpense(transaction, today))
            .Sum(transaction => -transaction.AmountCents);

        long jointShareBalance = 0;
        long jointExpenses = 0;
        var jointDtos = new List<DashboardJointDto>();

        if (!hasDemo)
        {
            foreach (var joint in ledgers.Where(ledger => ledger.Kind == LedgerKind.Joint))
            {
                var members = membersByLedger.GetValueOrDefault(joint.Id) ?? Array.Empty<JointMember>();
                if (members.Count == 0 || !members.Any(member => selectedIds.Contains(member.ProfileId)))
                {
                    continue;
                }

                var shares = sharesByLedger.GetValueOrDefault(joint.Id) ?? Array.Empty<JointShare>();
                var jointTransactions = transactionsByLedger.GetValueOrDefault(joint.Id) ?? Array.Empty<Transaction>();
                var monthlyExpenses = jointTransactions
                    .Where(transaction => IsCurrentMonthExpense(transaction, today))
                    .ToArray();
                var totalBalance = balancesByLedger.GetValueOrDefault(joint.Id);
                var memberDtos = new List<DashboardJointMemberDto>();

                foreach (var member in members.OrderBy(member => member.ProfileId))
                {
                    var currentShare = JointSharePolicy.ResolveShareBasisPoints(shares, member.ProfileId, today);
                    var memberBalance = JointSharePolicy.Allocate(totalBalance, currentShare);
                    var memberExpenses = monthlyExpenses.Sum(transaction => JointSharePolicy.Allocate(
                        -transaction.AmountCents,
                        JointSharePolicy.ResolveShareBasisPoints(shares, member.ProfileId, transaction.Date)));

                    var isSelected = selectedIds.Contains(member.ProfileId);
                    if (isSelected)
                    {
                        jointShareBalance += memberBalance;
                        jointExpenses += memberExpenses;
                    }

                    memberDtos.Add(new DashboardJointMemberDto(
                        member.ProfileId,
                        profileMap.GetValueOrDefault(member.ProfileId)?.Name ?? "Desconocido",
                        currentShare,
                        memberBalance,
                        memberExpenses,
                        isSelected));
                }

                jointDtos.Add(new DashboardJointDto(joint.Id, joint.Name, totalBalance, memberDtos));
            }
        }

        return new DashboardDto(
            selectedProfiles.Select(profile => new DashboardProfileDto(profile.Id, profile.Name)).ToArray(),
            personalBalance,
            jointShareBalance,
            personalBalance + jointShareBalance,
            personalExpenses + jointExpenses,
            jointDtos);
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

    private static bool IsCurrentMonthExpense(Transaction transaction, DateOnly today) =>
        transaction.Kind == TransactionKind.Normal
        && transaction.AmountCents < 0
        && transaction.Date.Year == today.Year
        && transaction.Date.Month == today.Month;
}
