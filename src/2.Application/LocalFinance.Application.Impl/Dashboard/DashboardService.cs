using LocalFinance.Application.Contracts.Dashboard;
using LocalFinance.Domain.Accounts;
using LocalFinance.Domain.Ledgers;
using LocalFinance.Domain.Profiles;
using LocalFinance.Domain.RepositoryContracts;
using LocalFinance.Domain.Transactions;
using LocalFinance.XCutting;

namespace LocalFinance.Application.Impl.Dashboard;

public sealed class DashboardService(
    IProfileRepository profiles,
    ILedgerRepository ledgers,
    IAccountRepository accounts,
    ITransactionRepository transactions) : IDashboardService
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

        var personalLedgers = allLedgers
            .Where(ledger => ledger.OwnerProfileId is { } ownerId
                && selectedIds.Contains(ownerId)
                && (hasDemo ? ledger.Kind == LedgerKind.Demo : ledger.Kind == LedgerKind.Personal))
            .ToArray();

        var personalBalance = personalLedgers.Sum(ledger => GetBalance(ledger.Id, allAccounts, allTransactions));
        var personalExpenses = allTransactions
            .Where(transaction => personalLedgers.Any(ledger => ledger.Id == transaction.LedgerId)
                && transaction.Kind == TransactionKind.Normal
                && transaction.AmountCents < 0
                && transaction.Date.Year == today.Year
                && transaction.Date.Month == today.Month)
            .Sum(transaction => -transaction.AmountCents);

        long jointShareBalance = 0;
        long jointExpenses = 0;
        var jointDtos = new List<DashboardJointDto>();

        if (!hasDemo)
        {
            var jointLedgers = allLedgers.Where(ledger => ledger.Kind == LedgerKind.Joint).ToArray();
            foreach (var joint in jointLedgers)
            {
                var members = await ledgers.ListJointMembersAsync(joint.Id, cancellationToken);
                if (members.Count == 0 || !members.Any(member => selectedIds.Contains(member.ProfileId)))
                {
                    continue;
                }

                var shares = await ledgers.ListJointSharesAsync(joint.Id, cancellationToken);
                var totalBalance = GetBalance(joint.Id, allAccounts, allTransactions);
                var memberDtos = new List<DashboardJointMemberDto>();

                foreach (var member in members.OrderBy(member => member.ProfileId))
                {
                    var currentShare = JointSharePolicy.ResolveShareBasisPoints(shares, member.ProfileId, today);
                    var memberBalance = RoundShare(totalBalance, currentShare);
                    var memberExpenses = allTransactions
                        .Where(transaction => transaction.LedgerId == joint.Id
                            && transaction.Kind == TransactionKind.Normal
                            && transaction.AmountCents < 0
                            && transaction.Date.Year == today.Year
                            && transaction.Date.Month == today.Month)
                        .Sum(transaction => RoundShare(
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

        var dto = new DashboardDto(
            selectedProfiles.Select(profile => new DashboardProfileDto(profile.Id, profile.Name)).ToArray(),
            personalBalance,
            jointShareBalance,
            personalBalance + jointShareBalance,
            personalExpenses + jointExpenses,
            jointDtos);

        return OperationResult<DashboardDto>.Success(dto);
    }

    private static long GetBalance(
        Guid ledgerId,
        IReadOnlyList<Account> accounts,
        IReadOnlyList<Transaction> transactions)
    {
        return accounts.Where(account => account.LedgerId == ledgerId).Sum(account => account.OpeningBalanceCents)
            + transactions.Where(transaction => transaction.LedgerId == ledgerId).Sum(transaction => transaction.AmountCents);
    }

    private static long RoundShare(long amountCents, int shareBasisPoints)
    {
        return (long)Math.Round(
            amountCents * (decimal)shareBasisPoints / JointShare.TotalBasisPoints,
            MidpointRounding.AwayFromZero);
    }
}
