using LocalFinance.Domain.Categories;
using LocalFinance.Domain.Ledgers;
using LocalFinance.Domain.Profiles;
using LocalFinance.Domain.Transactions;

namespace LocalFinance.Application.Impl.Dashboard;

internal sealed class DashboardReportContext
{
    public required IReadOnlyList<Profile> SelectedProfiles { get; init; }

    public required IReadOnlyDictionary<Guid, Profile> ProfileMap { get; init; }

    public required IReadOnlyList<Ledger> Ledgers { get; init; }

    public required IReadOnlyList<Transaction> Transactions { get; init; }

    public required IReadOnlyDictionary<Guid, long> BalancesByLedger { get; init; }

    public required IReadOnlyDictionary<Guid, IReadOnlyList<Transaction>> TransactionsByLedger { get; init; }

    public required IReadOnlyDictionary<Guid, IReadOnlyList<JointMember>> MembersByLedger { get; init; }

    public required IReadOnlyDictionary<Guid, IReadOnlyList<JointShare>> SharesByLedger { get; init; }

    public required IReadOnlyDictionary<Guid, string> CategoryNames { get; init; }

    public required HashSet<Guid> SelectedProfileIds { get; init; }

    public required bool HasDemo { get; init; }

    public required DateOnly Today { get; init; }
}
