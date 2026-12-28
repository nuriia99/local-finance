using FluentAssertions;

using LocalFinance.Application.Contracts.Dashboard;
using LocalFinance.Application.Contracts.Imports;
using LocalFinance.Application.Contracts.Ledgers;
using LocalFinance.Application.Contracts.Profiles;
using LocalFinance.Application.Contracts.Recurring;
using LocalFinance.Application.Contracts.Storage;
using LocalFinance.Domain.Profiles;
using LocalFinance.Presentation.WebApi.Controllers;
using LocalFinance.Presentation.WebApi.ViewModels;
using LocalFinance.XCutting;

using Microsoft.AspNetCore.Mvc;

using Xunit;

namespace LocalFinance.Presentation.Tests;

public sealed class DashboardControllerTests
{
    [Fact]
    public async Task Index_without_selection_should_open_real_profiles_only()
    {
        var real = new ProfileDto(Guid.NewGuid(), "Personal", ProfileKind.Real);
        var demo = new ProfileDto(Guid.NewGuid(), "Demo", ProfileKind.Demo);
        var dashboard = new DashboardDto([new DashboardProfileDto(real.Id, real.Name)], 100, 0, 100, 0, [], []);
        var controller = new DashboardController(
            new DashboardServiceStub(dashboard),
            new ProfileServiceStub([real, demo]),
            new UpdateStatusServiceStub(),
            new RecurringPlanServiceStub(),
            new LedgerServiceStub(),
            new StorageLimitServiceStub());

        var result = await controller.Index(null, CancellationToken.None);

        var view = result.Should().BeOfType<ViewResult>().Subject;
        var model = view.Model.Should().BeOfType<DashboardViewModel>().Subject;
        model.SelectedProfileIds.Should().ContainSingle().Which.Should().Be(real.Id);
        model.Dashboard.Should().NotBeNull();
        model.Error.Should().BeNull();
    }

    [Fact]
    public async Task Index_should_filter_recurring_plans_to_selected_real_ledgers()
    {
        var real = new ProfileDto(Guid.NewGuid(), "Personal", ProfileKind.Real);
        var demo = new ProfileDto(Guid.NewGuid(), "Demo", ProfileKind.Demo);
        var realLedgerId = Guid.NewGuid();
        var demoLedgerId = Guid.NewGuid();
        var dashboard = new DashboardDto([new DashboardProfileDto(real.Id, real.Name)], 100, 0, 100, 0, [], []);
        var controller = new DashboardController(
            new DashboardServiceStub(dashboard),
            new ProfileServiceStub([real, demo]),
            new UpdateStatusServiceStub(),
            new RecurringPlanServiceStub([Plan(realLedgerId, "Gimnasio"), Plan(demoLedgerId, "Demo plan")]),
            new LedgerServiceStub([
                new LedgerDto(realLedgerId, LocalFinance.Domain.Ledgers.LedgerKind.Personal, "Personal", real.Id, real.Name),
                new LedgerDto(demoLedgerId, LocalFinance.Domain.Ledgers.LedgerKind.Demo, "Demo", demo.Id, demo.Name)
            ]),
            new StorageLimitServiceStub());

        var result = await controller.Index(null, CancellationToken.None);

        var model = result.Should().BeOfType<ViewResult>().Subject.Model
            .Should().BeOfType<DashboardViewModel>().Subject;
        model.RecurringPlans.Should().ContainSingle(plan => plan.Name == "Gimnasio");
    }

    [Fact]
    public async Task Index_should_show_error_when_dashboard_fails()
    {
        var real = new ProfileDto(Guid.NewGuid(), "Personal", ProfileKind.Real);
        var controller = new DashboardController(
            new DashboardServiceStub(null, OperationResult<DashboardDto>.Failure("dashboard_no_profiles", "Selecciona un perfil.")),
            new ProfileServiceStub([real]),
            new UpdateStatusServiceStub(),
            new RecurringPlanServiceStub(),
            new LedgerServiceStub(),
            new StorageLimitServiceStub());

        var result = await controller.Index([real.Id], CancellationToken.None);

        var model = result.Should().BeOfType<ViewResult>().Subject.Model
            .Should().BeOfType<DashboardViewModel>().Subject;
        model.Dashboard.Should().BeNull();
        model.Error.Should().Be("Selecciona un perfil.");
    }

    private sealed class StorageLimitServiceStub : IStorageLimitService
    {
        public Task<StorageUsageDto> GetUsageAsync(CancellationToken cancellationToken) =>
            Task.FromResult(StorageUsage(usedBytes: 0));

        public Task<OperationResult> EnsureImportOrBackupAllowedAsync(CancellationToken cancellationToken) =>
            Task.FromResult(OperationResult.Success());

        private static StorageUsageDto StorageUsage(long usedBytes) =>
            new(usedBytes, 5L * 1024 * 1024 * 1024, 0, false, false);
    }

    private sealed class UpdateStatusServiceStub : IUpdateStatusService
    {
        public Task<UpdateStatusDto> GetStatusAsync(DateOnly today, CancellationToken cancellationToken) =>
            Task.FromResult(new UpdateStatusDto(null, [], []));
    }

    private sealed class RecurringPlanServiceStub(IReadOnlyList<RecurringPlanDto>? plans = null) : IRecurringPlanService
    {
        public Task<IReadOnlyList<RecurringPlanDto>> ListAsync(CancellationToken cancellationToken) =>
            Task.FromResult(plans ?? []);

        public Task<IReadOnlyList<RecurringCandidateDto>> DetectCandidatesAsync(
            DateOnly today,
            CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<RecurringCandidateDto>>([]);

        public Task<OperationResult<RecurringPlanDto>> CreateAsync(
            CreateRecurringPlanRequest request,
            CancellationToken cancellationToken) =>
            Task.FromResult(OperationResult<RecurringPlanDto>.Failure("not_used", "No usado en el test."));

        public Task<OperationResult> SetActiveAsync(
            Guid planId,
            bool isActive,
            CancellationToken cancellationToken) =>
            Task.FromResult(OperationResult.Failure("not_used", "No usado en el test."));
    }

    private sealed class LedgerServiceStub(IReadOnlyList<LedgerDto>? ledgers = null) : ILedgerService
    {
        public Task<IReadOnlyList<LedgerDto>> ListAsync(CancellationToken cancellationToken) =>
            Task.FromResult(ledgers ?? []);

        public Task<IReadOnlyList<JointShareDto>> ListJointSharesAsync(Guid ledgerId, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<JointShareDto>>([]);

        public Task<OperationResult<LedgerDto>> CreateJointAsync(
            string name,
            Guid member1Id,
            Guid member2Id,
            int share1BasisPoints,
            int share2BasisPoints,
            DateOnly effectiveFrom,
            DateOnly today,
            CancellationToken cancellationToken) =>
            Task.FromResult(OperationResult<LedgerDto>.Failure("not_used", "No usado en el test."));

        public Task<OperationResult> ChangeJointSharesAsync(
            Guid ledgerId,
            Guid member1Id,
            int share1BasisPoints,
            Guid member2Id,
            int share2BasisPoints,
            DateOnly effectiveDate,
            DateOnly today,
            CancellationToken cancellationToken) =>
            Task.FromResult(OperationResult.Failure("not_used", "No usado en el test."));
    }

    private sealed class DashboardServiceStub(DashboardDto? value, OperationResult<DashboardDto>? result = null) : IDashboardService
    {
        public Task<OperationResult<DashboardDto>> GetAsync(
            IReadOnlyCollection<Guid> profileIds,
            DateOnly today,
            CancellationToken cancellationToken) =>
            Task.FromResult(result ?? OperationResult<DashboardDto>.Success(value!));
    }

    private sealed class ProfileServiceStub(IReadOnlyList<ProfileDto> profiles) : IProfileService
    {
        public Task<IReadOnlyList<ProfileDto>> ListAsync(CancellationToken cancellationToken) =>
            Task.FromResult(profiles);

        public Task<OperationResult<ProfileDto>> CreateAsync(string name, CancellationToken cancellationToken) =>
            Task.FromResult(OperationResult<ProfileDto>.Failure("not_used", "No usado en el test."));

        public Task<OperationResult> DeleteAsync(Guid profileId, CancellationToken cancellationToken) =>
            Task.FromResult(OperationResult.Failure("not_used", "No usado en el test."));

        public Task<OperationResult> ResetDemoAsync(CancellationToken cancellationToken) =>
            Task.FromResult(OperationResult.Failure("not_used", "No usado en el test."));
    }

    private static RecurringPlanDto Plan(Guid ledgerId, string name) =>
        new(
            Guid.NewGuid(),
            ledgerId,
            LocalFinance.Domain.Recurring.RecurringPlanKind.Expense,
            name,
            3000,
            LocalFinance.Domain.Recurring.RecurringCadence.Monthly,
            10,
            new DateOnly(2027, 1, 10),
            Guid.NewGuid(),
            null,
            null,
            false,
            true,
            new DateOnly(2026, 10, 10),
            null,
            false,
            null,
            null,
            null,
            null);
}
