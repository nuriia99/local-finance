using LocalFinance.Application.Contracts.Dashboard;
using LocalFinance.Application.Contracts.Imports;
using LocalFinance.Application.Contracts.Profiles;
using LocalFinance.Application.Contracts.Recurring;
using LocalFinance.Application.Contracts.Storage;

namespace LocalFinance.Presentation.WebApi.ViewModels;

public sealed class DashboardViewModel
{
    public IReadOnlyList<ProfileDto> Profiles { get; init; } = [];

    public IReadOnlyList<Guid> SelectedProfileIds { get; init; } = [];

    public DashboardDto? Dashboard { get; init; }

    public UpdateStatusDto? UpdateStatus { get; init; }

    public IReadOnlyList<RecurringPlanDto> RecurringPlans { get; init; } = [];

    public StorageUsageDto? StorageUsage { get; init; }

    public string? Error { get; init; }
}
