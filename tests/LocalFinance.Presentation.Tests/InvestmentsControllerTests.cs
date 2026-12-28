using FluentAssertions;

using LocalFinance.Application.Contracts.Investments;
using LocalFinance.Application.Contracts.Ledgers;
using LocalFinance.Domain.Investments;
using LocalFinance.Domain.Ledgers;
using LocalFinance.Presentation.WebApi.Controllers;
using LocalFinance.Presentation.WebApi.ViewModels;
using LocalFinance.XCutting;

using Microsoft.AspNetCore.Mvc;

using Xunit;

namespace LocalFinance.Presentation.Tests;

public sealed class InvestmentsControllerTests
{
    [Fact]
    public async Task Index_should_show_only_personal_and_demo_ledgers()
    {
        var personal = new LedgerDto(Guid.NewGuid(), LedgerKind.Personal, "Personal", Guid.NewGuid(), "Personal");
        var joint = new LedgerDto(Guid.NewGuid(), LedgerKind.Joint, "Piso", null, null);
        var demo = new LedgerDto(Guid.NewGuid(), LedgerKind.Demo, "Demo", Guid.NewGuid(), "Demo");
        var portfolio = new InvestmentPortfolioDto(
            personal.Id,
            personal.Name,
            50000,
            60000,
            10000,
            [new InvestmentDto(Guid.NewGuid(), personal.Id, InvestmentKind.Fund, "Fondo", 60000, new DateOnly(2026, 12, 28))]);
        var controller = new InvestmentsController(
            new InvestmentServiceStub([portfolio]),
            new LedgerServiceStub([personal, joint, demo]));

        var result = await controller.Index(CancellationToken.None);

        var model = result.Should().BeOfType<ViewResult>().Subject.Model
            .Should().BeOfType<InvestmentsViewModel>().Subject;
        model.Portfolios.Should().ContainSingle();
        model.Ledgers.Select(ledger => ledger.Kind).Should().BeEquivalentTo([LedgerKind.Personal, LedgerKind.Demo]);
    }

    private sealed class InvestmentServiceStub(IReadOnlyList<InvestmentPortfolioDto> portfolios) : IInvestmentService
    {
        public Task<IReadOnlyList<InvestmentPortfolioDto>> ListPortfoliosAsync(CancellationToken cancellationToken) =>
            Task.FromResult(portfolios);

        public Task<OperationResult<InvestmentDto>> CreateAsync(
            Guid ledgerId,
            string name,
            InvestmentKind kind,
            CancellationToken cancellationToken) =>
            Task.FromResult(OperationResult<InvestmentDto>.Failure("not_used", "No usado en el test."));

        public Task<OperationResult<InvestmentDto>> AddValuationAsync(
            Guid investmentId,
            DateOnly date,
            long valueCents,
            DateOnly today,
            CancellationToken cancellationToken) =>
            Task.FromResult(OperationResult<InvestmentDto>.Failure("not_used", "No usado en el test."));
    }

    private sealed class LedgerServiceStub(IReadOnlyList<LedgerDto> ledgers) : ILedgerService
    {
        public Task<IReadOnlyList<LedgerDto>> ListAsync(CancellationToken cancellationToken) =>
            Task.FromResult(ledgers);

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
}
