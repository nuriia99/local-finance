using FluentAssertions;

using LocalFinance.Application.Impl.Suggestions;
using LocalFinance.Domain.Accounts;
using LocalFinance.Domain.Ledgers;
using LocalFinance.Domain.Transactions;

using Xunit;

namespace LocalFinance.Application.Tests;

public sealed class CategorySuggestionTests
{
    [Fact]
    public async Task Should_suggest_repeated_bizum_and_assign_on_accept()
    {
        var store = new FakeStore();
        var ledger = Ledger.CreatePersonal(Guid.NewGuid());
        var account = Account.Create(ledger.Id, null, "Cuenta", AccountType.Checking, 0);
        var today = new DateOnly(2026, 12, 27);
        var first = Transaction.CreateExpense(ledger.Id, account.Id, today.AddDays(-2), "Bizum Juan", 1000, null);
        var second = Transaction.CreateExpense(ledger.Id, account.Id, today.AddDays(-1), "Bizum Luis", 2000, null);
        store.Ledgers.Add(ledger);
        store.Accounts.Add(account);
        store.Transactions.AddRange([first, second]);
        var service = new CategorySuggestionService(store, store, store, store);

        var suggestions = await service.ListAsync(today, CancellationToken.None);
        var suggestion = suggestions.Should().ContainSingle(item => item.Name == "Bizum").Subject;
        var accept = await service.AcceptAsync(
            ledger.Id,
            suggestion.Name,
            suggestion.Samples.Select(sample => sample.TransactionId).ToArray(),
            CancellationToken.None);

        accept.IsSuccess.Should().BeTrue();
        store.Categories.Should().ContainSingle(category => category.Name == "Bizum");
        first.CategoryId.Should().NotBeNull();
        second.CategoryId.Should().Be(first.CategoryId);
    }
}
