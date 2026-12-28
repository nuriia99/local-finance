using FluentAssertions;

using LocalFinance.Application.Impl.Investments;
using LocalFinance.Domain.Accounts;
using LocalFinance.Domain.Categories;
using LocalFinance.Domain.Investments;
using LocalFinance.Domain.Ledgers;
using LocalFinance.Domain.Profiles;
using LocalFinance.Domain.Transactions;

using Xunit;

namespace LocalFinance.Application.Tests;

public sealed class InvestmentTests
{
    private static readonly DateOnly Today = new(2026, 12, 28);

    [Fact]
    public async Task Create_should_validate_ledger_name_and_duplicates()
    {
        var store = BuildStore(out var personalLedger, out _, out _);
        var service = BuildService(store);

        var created = await service.CreateAsync(personalLedger.Id, "Fondo indexado", InvestmentKind.Fund, CancellationToken.None);
        var duplicate = await service.CreateAsync(personalLedger.Id, "fondo indexado", InvestmentKind.Fund, CancellationToken.None);
        var joint = await service.CreateAsync(store.Ledgers.Single(ledger => ledger.Kind == LedgerKind.Joint).Id, "Fondo", InvestmentKind.Fund, CancellationToken.None);
        var emptyName = await service.CreateAsync(personalLedger.Id, " ", InvestmentKind.Fund, CancellationToken.None);

        created.IsSuccess.Should().BeTrue();
        duplicate.Error!.Code.Should().Be("investment_name_duplicate");
        joint.Error!.Code.Should().Be("investment_ledger_not_personal");
        emptyName.Error!.Code.Should().Be("investment_name_required");
    }

    [Fact]
    public async Task Portfolio_should_compare_investment_expenses_with_latest_valuations()
    {
        var store = BuildStore(out var personalLedger, out var investmentCategory, out var otherCategory);
        var service = BuildService(store);
        var created = await service.CreateAsync(personalLedger.Id, "Fondo indexado", InvestmentKind.Fund, CancellationToken.None);
        var investmentId = created.Value!.Id;
        var future = await service.AddValuationAsync(investmentId, Today.AddDays(1), 100000, Today, CancellationToken.None);
        var negative = await service.AddValuationAsync(investmentId, Today, -1, Today, CancellationToken.None);
        await service.AddValuationAsync(investmentId, new DateOnly(2026, 1, 1), 120000, Today, CancellationToken.None);
        var latest = await service.AddValuationAsync(investmentId, new DateOnly(2026, 2, 1), 150000, Today, CancellationToken.None);

        var portfolios = await service.ListPortfoliosAsync(CancellationToken.None);

        future.Error!.Code.Should().Be("investment_value_date_future");
        negative.Error!.Code.Should().Be("investment_value_invalid");
        latest.IsSuccess.Should().BeTrue();
        latest.Value!.LatestValueCents.Should().Be(150000);
        latest.Value.LatestValuationDate.Should().Be(new DateOnly(2026, 2, 1));
        var portfolio = portfolios.Should().ContainSingle(item => item.LedgerId == personalLedger.Id).Subject;
        portfolio.ContributedCents.Should().Be(50000);
        portfolio.CurrentValueCents.Should().Be(150000);
        portfolio.GainCents.Should().Be(100000);
        portfolio.Investments.Should().ContainSingle(investment => investment.Id == investmentId);
        portfolios.Should().NotContain(item => item.LedgerId == store.Ledgers.Single(ledger => ledger.Kind == LedgerKind.Joint).Id);
        _ = investmentCategory;
        _ = otherCategory;
    }

    private static InvestmentService BuildService(FakeStore store) =>
        new(store, store, store, store, store, store);

    private static FakeStore BuildStore(
        out Ledger personalLedger,
        out Category investmentCategory,
        out Category otherCategory)
    {
        var store = new FakeStore();
        var profile = Profile.CreateReal("Personal");
        var otherProfile = Profile.CreateReal("Otra");
        personalLedger = Ledger.CreatePersonal(profile.Id);
        var jointLedger = Ledger.CreateJoint("Piso");
        var account = Account.Create(personalLedger.Id, null, "Cuenta", AccountType.Checking, 0);
        var jointAccount = Account.Create(jointLedger.Id, null, "Conjunta", AccountType.Checking, 0);
        investmentCategory = Category.CreateDefaultInvestment(personalLedger.Id);
        otherCategory = Category.Create(personalLedger.Id, "Ocio");
        store.Profiles.AddRange([profile, otherProfile]);
        store.Ledgers.AddRange([personalLedger, jointLedger]);
        store.Accounts.AddRange([account, jointAccount]);
        store.Categories.AddRange([investmentCategory, otherCategory]);
        store.Transactions.AddRange([
            Transaction.CreateExpense(personalLedger.Id, account.Id, Today, "Aportacion fondo", 50000, investmentCategory.Id),
            Transaction.CreateExpense(personalLedger.Id, account.Id, Today, "Cena", 2000, otherCategory.Id),
            Transaction.CreateIncome(personalLedger.Id, account.Id, Today, "Devolucion", 1000, investmentCategory.Id),
            Transaction.CreateExpense(jointLedger.Id, jointAccount.Id, Today, "Aportacion conjunta", 40000, null)
        ]);
        return store;
    }
}
