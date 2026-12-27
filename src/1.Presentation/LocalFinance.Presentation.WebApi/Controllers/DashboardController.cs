using LocalFinance.Application.Contracts.Dashboard;
using LocalFinance.Application.Contracts.Imports;
using LocalFinance.Application.Contracts.Ledgers;
using LocalFinance.Application.Contracts.Profiles;
using LocalFinance.Application.Contracts.Recurring;
using LocalFinance.Application.Contracts.Storage;
using LocalFinance.Domain.Ledgers;
using LocalFinance.Domain.Profiles;
using LocalFinance.Presentation.WebApi.ViewModels;

using Microsoft.AspNetCore.Mvc;

namespace LocalFinance.Presentation.WebApi.Controllers;

public sealed class DashboardController(
    IDashboardService dashboardService,
    IProfileService profileService,
    IUpdateStatusService updateStatusService,
    IRecurringPlanService recurringPlanService,
    ILedgerService ledgerService,
    IStorageLimitService storageLimitService) : Controller
{
    [HttpGet("/")]
    public async Task<IActionResult> Index([FromQuery] Guid[]? profileIds, CancellationToken cancellationToken)
    {
        var profiles = await profileService.ListAsync(cancellationToken);
        var selected = profileIds is { Length: > 0 }
            ? profileIds
            : profiles.Where(profile => profile.Kind == ProfileKind.Real).Select(profile => profile.Id).ToArray();

        var today = DateOnly.FromDateTime(DateTime.Today);
        var result = await dashboardService.GetAsync(selected, today, cancellationToken);
        var updateStatus = await updateStatusService.GetStatusAsync(today, cancellationToken);
        var recurringPlans = await recurringPlanService.ListAsync(cancellationToken);
        var ledgers = await ledgerService.ListAsync(cancellationToken);
        var storageUsage = await storageLimitService.GetUsageAsync(cancellationToken);

        var model = new DashboardViewModel
        {
            Profiles = profiles,
            SelectedProfileIds = selected,
            Dashboard = result.IsSuccess ? result.Value : null,
            UpdateStatus = updateStatus,
            RecurringPlans = FilterRecurringPlans(recurringPlans, ledgers, profiles, selected),
            StorageUsage = storageUsage,
            Error = result.Error?.Message
        };

        return View(model);
    }

    private static IReadOnlyList<RecurringPlanDto> FilterRecurringPlans(
        IReadOnlyList<RecurringPlanDto> plans,
        IReadOnlyList<LedgerDto> ledgers,
        IReadOnlyList<ProfileDto> profiles,
        IReadOnlyCollection<Guid> selectedProfileIds)
    {
        var selectedSet = selectedProfileIds.ToHashSet();
        var demoOnly = profiles
            .Where(profile => selectedSet.Contains(profile.Id))
            .All(profile => profile.Kind == ProfileKind.Demo);
        var ledgerMap = ledgers.ToDictionary(ledger => ledger.Id);

        return plans
            .Where(plan =>
            {
                if (!ledgerMap.TryGetValue(plan.LedgerId, out var ledger))
                {
                    return false;
                }

                return ledger.Kind switch
                {
                    LedgerKind.Demo => demoOnly,
                    LedgerKind.Personal => ledger.OwnerProfileId is { } ownerId && selectedSet.Contains(ownerId),
                    LedgerKind.Joint => !demoOnly,
                    _ => false
                };
            })
            .ToArray();
    }
}
