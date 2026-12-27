using FluentAssertions;

using LocalFinance.Application.Impl.Dashboard;
using LocalFinance.Application.Impl.Finance;
using LocalFinance.Application.Impl.Ledgers;
using LocalFinance.Application.Impl.Profiles;
using LocalFinance.Application.Impl.Rules;
using LocalFinance.Domain.Accounts;
using LocalFinance.Domain.Categories;
using LocalFinance.Domain.Institutions;
using LocalFinance.Domain.Ledgers;
using LocalFinance.Domain.Profiles;
using LocalFinance.Domain.Transactions;

using Xunit;

namespace LocalFinance.Application.Tests;

public sealed class ApplicationServiceTests
{
    private static readonly DateOnly Today = new(2026, 12, 26);

    [Fact]
    public async Task Create_profile_should_create_personal_ledger_and_investment_category()
    {
        var store = new FakeStore();
        var service = new ProfileService(store, store, store, store, store);

        var result = await service.CreateAsync("Personal", CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        store.Profiles.Should().ContainSingle(profile => profile.Name == "Personal");
        store.Ledgers.Should().ContainSingle(ledger => ledger.Kind == LedgerKind.Personal);
        store.Categories.Should().ContainSingle(category => category.Name == Category.DefaultInvestmentName);
        store.SaveCount.Should().Be(1);
    }

    [Fact]
    public async Task Create_profile_should_reject_duplicate_name()
    {
        var store = new FakeStore();
        store.Profiles.Add(Profile.CreateReal("Personal"));
        var service = new ProfileService(store, store, store, store, store);

        var result = await service.CreateAsync("Personal", CancellationToken.None);

        result.IsFailure.Should().BeTrue();
        result.Error!.Code.Should().Be("profile_name_duplicate");
    }

    [Fact]
    public async Task Demo_profile_should_not_be_deleted()
    {
        var store = new FakeStore();
        var demo = Profile.CreateDemo();
        store.Profiles.Add(demo);
        var service = new ProfileService(store, store, store, store, store);

        var result = await service.DeleteAsync(demo.Id, CancellationToken.None);

        result.Error!.Code.Should().Be("demo_profile_cannot_be_deleted");
    }

    [Fact]
    public async Task Profile_in_joint_should_not_be_deleted()
    {
        var store = new FakeStore();
        var profile = Profile.CreateReal("Personal");
        var joint = Ledger.CreateJoint("Piso");
        store.Profiles.Add(profile);
        store.Ledgers.Add(joint);
        store.Members.Add(new JointMember(joint.Id, profile.Id, DateTimeOffset.UtcNow));
        var service = new ProfileService(store, store, store, store, store);

        var result = await service.DeleteAsync(profile.Id, CancellationToken.None);

        result.Error!.Code.Should().Be("profile_in_joint");
        store.Profiles.Should().Contain(profile);
    }

    [Fact]
    public async Task Delete_profile_should_cascade_its_ledger_data()
    {
        var store = new FakeStore();
        var profile = Profile.CreateReal("Personal");
        var ledger = Ledger.CreatePersonal(profile.Id);
        store.Profiles.Add(profile);
        store.Ledgers.Add(ledger);
        store.Accounts.Add(Account.Create(ledger.Id, null, "Cuenta", AccountType.Checking, 1000));
        store.Categories.Add(Category.CreateDefaultInvestment(ledger.Id));
        var service = new ProfileService(store, store, store, store, store);

        var result = await service.DeleteAsync(profile.Id, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        store.Profiles.Should().BeEmpty();
        store.Ledgers.Should().BeEmpty();
        store.Accounts.Should().BeEmpty();
        store.Categories.Should().BeEmpty();
    }

    [Fact]
    public async Task Reset_demo_should_recreate_empty_demo_ledger()
    {
        var store = new FakeStore();
        var demo = Profile.CreateDemo();
        var oldLedger = Ledger.CreateDemo(demo.Id);
        store.Profiles.Add(demo);
        store.Ledgers.Add(oldLedger);
        store.Accounts.Add(Account.Create(oldLedger.Id, null, "Cuenta demo", AccountType.Checking, 1000));
        store.Categories.Add(Category.CreateDefaultInvestment(oldLedger.Id));
        var service = new ProfileService(store, store, store, store, store);

        var result = await service.ResetDemoAsync(CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        store.Profiles.Should().ContainSingle(profile => profile.Id == demo.Id);
        store.Ledgers.Should().ContainSingle(ledger => ledger.Kind == LedgerKind.Demo && ledger.Id != oldLedger.Id);
        store.Accounts.Should().BeEmpty();
        store.Categories.Should().ContainSingle(category => category.LedgerId == store.Ledgers[0].Id);
    }

    [Fact]
    public async Task Create_joint_should_add_two_members_shares_and_default_category()
    {
        var store = new FakeStore();
        var first = Profile.CreateReal("Uno");
        var second = Profile.CreateReal("Dos");
        store.Profiles.AddRange([first, second]);
        var service = new LedgerService(store, store, store, store, store, new JointLedgerValidator(store, store, store));

        var result = await service.CreateJointAsync(
            "Piso",
            first.Id,
            second.Id,
            4000,
            6000,
            Today,
            Today,
            CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value!.Kind.Should().Be(LedgerKind.Joint);
        store.Members.Should().HaveCount(2);
        store.Shares.Should().ContainSingle(share => share.ProfileId == first.Id && share.ShareBasisPoints == 4000);
        store.Shares.Should().ContainSingle(share => share.ProfileId == second.Id && share.ShareBasisPoints == 6000);
        store.Categories.Should().ContainSingle(category => category.Name == Category.DefaultInvestmentName);
    }

    [Fact]
    public async Task Create_joint_should_reject_demo_member()
    {
        var store = new FakeStore();
        var real = Profile.CreateReal("Uno");
        var demo = Profile.CreateDemo();
        store.Profiles.AddRange([real, demo]);
        var service = new LedgerService(store, store, store, store, store, new JointLedgerValidator(store, store, store));

        var result = await service.CreateJointAsync("Piso", real.Id, demo.Id, 50, 50, Today, Today, CancellationToken.None);

        result.Error!.Code.Should().Be("joint_member_must_be_real");
    }

    [Fact]
    public async Task Change_joint_shares_should_add_future_history_and_reject_past_date()
    {
        var store = new FakeStore();
        var first = Profile.CreateReal("Uno");
        var second = Profile.CreateReal("Dos");
        var joint = Ledger.CreateJoint("Piso");
        store.Profiles.AddRange([first, second]);
        store.Ledgers.Add(joint);
        store.Members.AddRange([
            new JointMember(joint.Id, first.Id, DateTimeOffset.UtcNow),
            new JointMember(joint.Id, second.Id, DateTimeOffset.UtcNow)
        ]);
        store.Shares.AddRange([
            new JointShare(Guid.NewGuid(), joint.Id, first.Id, 5000, Today, DateTimeOffset.UtcNow),
            new JointShare(Guid.NewGuid(), joint.Id, second.Id, 5000, Today, DateTimeOffset.UtcNow)
        ]);
        var service = new LedgerService(store, store, store, store, store, new JointLedgerValidator(store, store, store));

        var future = Today.AddDays(1);
        var success = await service.ChangeJointSharesAsync(
            joint.Id,
            first.Id,
            4000,
            second.Id,
            6000,
            future,
            Today,
            CancellationToken.None);
        var past = await service.ChangeJointSharesAsync(
            joint.Id,
            first.Id,
            3000,
            second.Id,
            7000,
            Today.AddDays(-1),
            Today,
            CancellationToken.None);

        success.IsSuccess.Should().BeTrue();
        store.Shares.Should().HaveCount(4);
        past.Error!.Code.Should().Be("joint_share_date_in_past");
    }

    [Fact]
    public async Task Account_service_should_reject_institution_from_other_ledger()
    {
        var store = new FakeStore();
        var firstLedger = Ledger.CreatePersonal(Guid.NewGuid());
        var secondLedger = Ledger.CreatePersonal(Guid.NewGuid());
        var otherInstitution = Institution.Create(secondLedger.Id, "Otra");
        store.Ledgers.AddRange([firstLedger, secondLedger]);
        store.Institutions.Add(otherInstitution);
        var service = new AccountService(store, store, store, store);

        var result = await service.CreateAsync(firstLedger.Id, otherInstitution.Id, "Cuenta", AccountType.Checking, 0, CancellationToken.None);

        result.Error!.Code.Should().Be("institution_not_found");
    }

    [Fact]
    public async Task Transfer_service_should_create_two_legs_for_joint_contribution()
    {
        var store = BuildJointContributionStore(out var profile, out var personalLedger, out var jointLedger, out var personalAccount, out var jointAccount);
        var service = new TransactionService(store, store, store, store, store, new CategorizationRuleApplier(new RuleMatchRecorder(store)), new TransferValidator(store, store, store));

        var result = await service.AddTransferAsync(
            personalAccount.Id,
            jointAccount.Id,
            TransferKind.JointContribution,
            Today,
            "Aportacion",
            40000,
            CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        store.Transactions.Should().HaveCount(2);
        store.Transactions.Should().OnlyContain(transaction => transaction.Kind == TransactionKind.Transfer);
        store.Transactions.Should().Contain(transaction => transaction.LedgerId == personalLedger.Id && transaction.AmountCents == -40000);
        store.Transactions.Should().Contain(transaction => transaction.LedgerId == jointLedger.Id && transaction.AmountCents == 40000);
        store.Members.Should().Contain(jointMember => jointMember.ProfileId == profile.Id && jointMember.LedgerId == jointLedger.Id);
    }

    [Fact]
    public async Task Transfer_service_should_reject_invalid_transfer_policies()
    {
        var store = BuildJointContributionStore(out _, out _, out _, out var personalAccount, out var jointAccount);
        var service = new TransactionService(
            store,
            store,
            store,
            store,
            store,
            new CategorizationRuleApplier(new RuleMatchRecorder(store)),
            new TransferValidator(store, store, store));

        var internalAcrossLedgers = await service.AddTransferAsync(
            personalAccount.Id,
            jointAccount.Id,
            TransferKind.Internal,
            Today,
            "Interna",
            1000,
            CancellationToken.None);
        var wrongContributionDirection = await service.AddTransferAsync(
            jointAccount.Id,
            personalAccount.Id,
            TransferKind.JointContribution,
            Today,
            "Aportacion",
            1000,
            CancellationToken.None);

        internalAcrossLedgers.Error!.Code.Should().Be("internal_transfer_same_ledger");
        wrongContributionDirection.Error!.Code.Should().Be("joint_contribution_invalid");
        store.Transactions.Should().BeEmpty();
    }

    [Fact]
    public async Task Dashboard_should_apply_40_60_shares_without_double_counting()
    {
        var store = BuildDashboardStore();
        var service = new DashboardService(store, store, store, store, store, store);
        var first = store.Profiles.Single(profile => profile.Name == "Uno");
        var second = store.Profiles.Single(profile => profile.Name == "Dos");

        var firstResult = await service.GetAsync([first.Id], Today, CancellationToken.None);
        var bothResult = await service.GetAsync([first.Id, second.Id], Today, CancellationToken.None);

        firstResult.IsSuccess.Should().BeTrue();
        firstResult.Value!.PersonalBalanceCents.Should().Be(50000);
        firstResult.Value.JointShareCents.Should().Be(2000);
        firstResult.Value.NetWorthCents.Should().Be(52000);
        firstResult.Value.CurrentMonthExpensesCents.Should().Be(24000);
        firstResult.Value.Categories.Should().ContainSingle(category => category.Name == "Sin categoria" && category.ExpensesCents == 24000);

        bothResult.IsSuccess.Should().BeTrue();
        bothResult.Value!.PersonalBalanceCents.Should().Be(100000);
        bothResult.Value.JointShareCents.Should().Be(5000);
        bothResult.Value.NetWorthCents.Should().Be(105000);
        bothResult.Value.CurrentMonthExpensesCents.Should().Be(45000);
        bothResult.Value.Categories.Should().ContainSingle(category => category.Name == "Sin categoria" && category.ExpensesCents == 45000);
    }

    [Fact]
    public async Task Dashboard_should_reject_mixing_demo_and_real_profiles()
    {
        var store = new FakeStore();
        var real = Profile.CreateReal("Personal");
        var demo = Profile.CreateDemo();
        store.Profiles.AddRange([real, demo]);
        var service = new DashboardService(store, store, store, store, store, store);

        var result = await service.GetAsync([real.Id, demo.Id], Today, CancellationToken.None);

        result.Error!.Code.Should().Be("dashboard_mix_demo_real");
    }

    private static FakeStore BuildJointContributionStore(
        out Profile member,
        out Ledger personalLedger,
        out Ledger jointLedger,
        out Account personalAccount,
        out Account jointAccount)
    {
        var store = new FakeStore();
        member = Profile.CreateReal("Uno");
        var other = Profile.CreateReal("Dos");
        personalLedger = Ledger.CreatePersonal(member.Id);
        jointLedger = Ledger.CreateJoint("Piso");
        personalAccount = Account.Create(personalLedger.Id, null, "Mi cuenta", AccountType.Checking, 100000);
        jointAccount = Account.Create(jointLedger.Id, null, "Conjunta", AccountType.Checking, 0);

        store.Profiles.AddRange([member, other]);
        store.Ledgers.AddRange([personalLedger, jointLedger]);
        store.Accounts.AddRange([personalAccount, jointAccount]);
        store.Members.AddRange([
            new JointMember(jointLedger.Id, member.Id, DateTimeOffset.UtcNow),
            new JointMember(jointLedger.Id, other.Id, DateTimeOffset.UtcNow)
        ]);
        store.Shares.AddRange([
            new JointShare(Guid.NewGuid(), jointLedger.Id, member.Id, 5000, Today, DateTimeOffset.UtcNow),
            new JointShare(Guid.NewGuid(), jointLedger.Id, other.Id, 5000, Today, DateTimeOffset.UtcNow)
        ]);
        return store;
    }

    private static FakeStore BuildDashboardStore()
    {
        var store = new FakeStore();
        var first = Profile.CreateReal("Uno");
        var second = Profile.CreateReal("Dos");
        var firstLedger = Ledger.CreatePersonal(first.Id);
        var secondLedger = Ledger.CreatePersonal(second.Id);
        var joint = Ledger.CreateJoint("Piso");
        var firstAccount = Account.Create(firstLedger.Id, null, "Cuenta Uno", AccountType.Checking, 100000);
        var secondAccount = Account.Create(secondLedger.Id, null, "Cuenta Dos", AccountType.Checking, 50000);
        var jointAccount = Account.Create(joint.Id, null, "Conjunta", AccountType.Checking, 0);

        store.Profiles.AddRange([first, second]);
        store.Ledgers.AddRange([firstLedger, secondLedger, joint]);
        store.Accounts.AddRange([firstAccount, secondAccount, jointAccount]);
        store.Members.AddRange([
            new JointMember(joint.Id, first.Id, DateTimeOffset.UtcNow),
            new JointMember(joint.Id, second.Id, DateTimeOffset.UtcNow)
        ]);
        store.Shares.AddRange([
            new JointShare(Guid.NewGuid(), joint.Id, first.Id, 4000, Today, DateTimeOffset.UtcNow),
            new JointShare(Guid.NewGuid(), joint.Id, second.Id, 6000, Today, DateTimeOffset.UtcNow)
        ]);
        store.Transactions.AddRange([
            Transaction.CreateTransferLeg(firstLedger.Id, firstAccount.Id, Today, "Aportacion", -40000, Guid.NewGuid(), TransferKind.JointContribution),
            Transaction.CreateTransferLeg(joint.Id, jointAccount.Id, Today, "Aportacion", 40000, Guid.NewGuid(), TransferKind.JointContribution),
            Transaction.CreateExpense(joint.Id, jointAccount.Id, Today, "Supermercado", 35000, null),
            Transaction.CreateExpense(firstLedger.Id, firstAccount.Id, Today, "Cena", 10000, null)
        ]);
        return store;
    }
}
