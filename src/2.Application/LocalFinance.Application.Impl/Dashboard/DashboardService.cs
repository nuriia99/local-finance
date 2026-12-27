using LocalFinance.Application.Contracts.Dashboard;
using LocalFinance.Domain.Profiles;
using LocalFinance.Domain.RepositoryContracts;
using LocalFinance.XCutting;

namespace LocalFinance.Application.Impl.Dashboard;

public sealed class DashboardService(
    IProfileRepository profiles,
    ILedgerRepository ledgers,
    IJointLedgerRepository jointLedgers,
    IAccountRepository accounts,
    ITransactionRepository transactions,
    ICategoryRepository categories) : IDashboardService
{
    public async Task<OperationResult<DashboardDto>> GetAsync(
        IReadOnlyCollection<Guid> profileIds,
        DateOnly today,
        CancellationToken cancellationToken)
    {
        var selectedIds = profileIds.Distinct().ToHashSet();
        if (selectedIds.Count == 0)
        {
            return OperationResult<DashboardDto>.Failure("dashboard_no_profiles", "Selecciona al menos un perfil.");
        }

        var allProfiles = await profiles.ListAsync(cancellationToken);
        var profileMap = allProfiles.ToDictionary(profile => profile.Id);
        var selectedProfiles = new List<Profile>();
        foreach (var profileId in selectedIds)
        {
            if (!profileMap.TryGetValue(profileId, out var profile))
            {
                return OperationResult<DashboardDto>.Failure("dashboard_profile_not_found", "Uno de los perfiles seleccionados no existe.");
            }

            selectedProfiles.Add(profile);
        }

        var hasDemo = selectedProfiles.Any(profile => profile.Kind == ProfileKind.Demo);
        if (hasDemo && selectedProfiles.Count > 1)
        {
            return OperationResult<DashboardDto>.Failure("dashboard_mix_demo_real", "El perfil demo solo se puede abrir solo; no se mezcla con perfiles reales.");
        }

        var allLedgers = await ledgers.ListAsync(cancellationToken);
        var allAccounts = await accounts.ListAsync(cancellationToken);
        var allTransactions = await transactions.ListAsync(cancellationToken);
        var allMembers = await jointLedgers.ListAllMembersAsync(cancellationToken);
        var allShares = await jointLedgers.ListAllSharesAsync(cancellationToken);
        var allCategories = await categories.ListAsync(cancellationToken);

        var report = DashboardReportCalculator.Build(
            selectedProfiles,
            profileMap,
            allLedgers,
            allAccounts,
            allTransactions,
            allMembers,
            allShares,
            allCategories,
            today);

        return OperationResult<DashboardDto>.Success(report);
    }
}
