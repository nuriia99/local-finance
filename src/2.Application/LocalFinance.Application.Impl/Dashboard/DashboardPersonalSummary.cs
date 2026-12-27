namespace LocalFinance.Application.Impl.Dashboard;

internal sealed record DashboardPersonalSummary(
    long Balance,
    long Expenses,
    HashSet<Guid> LedgerIds);
