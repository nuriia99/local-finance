using FluentAssertions;

using LocalFinance.Application.Contracts.Dashboard;
using LocalFinance.Application.Contracts.Imports;
using LocalFinance.Application.Contracts.Profiles;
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
            new UpdateStatusServiceStub());

        var result = await controller.Index(null, CancellationToken.None);

        var view = result.Should().BeOfType<ViewResult>().Subject;
        var model = view.Model.Should().BeOfType<DashboardViewModel>().Subject;
        model.SelectedProfileIds.Should().ContainSingle().Which.Should().Be(real.Id);
        model.Dashboard.Should().NotBeNull();
        model.Error.Should().BeNull();
    }

    [Fact]
    public async Task Index_should_show_error_when_dashboard_fails()
    {
        var real = new ProfileDto(Guid.NewGuid(), "Personal", ProfileKind.Real);
        var controller = new DashboardController(
            new DashboardServiceStub(null, OperationResult<DashboardDto>.Failure("dashboard_no_profiles", "Selecciona un perfil.")),
            new ProfileServiceStub([real]),
            new UpdateStatusServiceStub());

        var result = await controller.Index([real.Id], CancellationToken.None);

        var model = result.Should().BeOfType<ViewResult>().Subject.Model
            .Should().BeOfType<DashboardViewModel>().Subject;
        model.Dashboard.Should().BeNull();
        model.Error.Should().Be("Selecciona un perfil.");
    }

    private sealed class UpdateStatusServiceStub : IUpdateStatusService
    {
        public Task<UpdateStatusDto> GetStatusAsync(DateOnly today, CancellationToken cancellationToken) =>
            Task.FromResult(new UpdateStatusDto(null, [], []));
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
}
