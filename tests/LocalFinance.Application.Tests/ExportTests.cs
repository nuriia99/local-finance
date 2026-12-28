using System.Text;
using System.Text.Json;

using FluentAssertions;

using LocalFinance.Application.Impl.Export;
using LocalFinance.Domain.Accounts;
using LocalFinance.Domain.Categories;
using LocalFinance.Domain.Investments;
using LocalFinance.Domain.Ledgers;
using LocalFinance.Domain.Profiles;
using LocalFinance.Domain.Transactions;

using Xunit;

namespace LocalFinance.Application.Tests;

public sealed class ExportTests
{
    [Fact]
    public async Task Export_json_should_include_all_main_data()
    {
        var store = BuildStore();
        var service = BuildService(store);

        var result = await service.ExportJsonAsync(CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value!.FileName.Should().EndWith(".json");
        result.Value.ContentType.Should().Be("application/json");
        using var document = JsonDocument.Parse(result.Value.Content);
        var root = document.RootElement;
        root.TryGetProperty("exportedAt", out _).Should().BeTrue();
        root.GetProperty("profiles").GetArrayLength().Should().Be(1);
        root.GetProperty("profiles")[0].GetProperty("kind").GetString().Should().Be("Real");
        root.GetProperty("ledgers").GetArrayLength().Should().Be(1);
        root.GetProperty("accounts").GetArrayLength().Should().Be(1);
        root.GetProperty("categories").GetArrayLength().Should().Be(1);
        root.GetProperty("transactions").GetArrayLength().Should().Be(1);
        var transaction = root.GetProperty("transactions")[0];
        transaction.GetProperty("description").GetString().Should().Be("Cafe, \"bar\"");
        transaction.GetProperty("amountCents").GetInt64().Should().Be(-1234);
        transaction.GetProperty("categorySource").GetString().Should().Be("Manual");
        root.GetProperty("investments").GetArrayLength().Should().Be(1);
        root.GetProperty("investmentValuations").GetArrayLength().Should().Be(1);
    }

    [Fact]
    public async Task Export_csv_should_escape_fields_and_resolve_names()
    {
        var store = BuildStore();
        var service = BuildService(store);

        var result = await service.ExportTransactionsCsvAsync(CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value!.FileName.Should().EndWith(".csv");
        result.Value.ContentType.Should().Be("text/csv; charset=utf-8");
        var csv = Encoding.UTF8.GetString(result.Value.Content);
        var lines = csv.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries);
        lines.Should().HaveCount(2);
        lines[0].Should().Be("Fecha,Ledger,Cuenta,Concepto,Importe,Tipo,Categoria");
        lines[1].Should().Contain("Personal");
        lines[1].Should().Contain("Cuenta");
        lines[1].Should().Contain("\"Cafe, \"\"bar\"\"\"");
        lines[1].Should().Contain("-12.34");
        lines[1].Should().Contain("Gasto");
        lines[1].Should().Contain("Ocio");
    }

    private static ExportService BuildService(FakeStore store)
    {
        var loader = new ExportDataLoader(
            store,
            store,
            store,
            store,
            store,
            store,
            store,
            store,
            store,
            store,
            store,
            store,
            store);
        return new ExportService(loader);
    }

    private static FakeStore BuildStore()
    {
        var store = new FakeStore();
        var profile = Profile.CreateReal("Personal");
        var ledger = Ledger.CreatePersonal(profile.Id);
        var account = Account.Create(ledger.Id, null, "Cuenta", AccountType.Checking, 0);
        var category = Category.Create(ledger.Id, "Ocio");
        store.Profiles.Add(profile);
        store.Ledgers.Add(ledger);
        store.Accounts.Add(account);
        store.Categories.Add(category);
        store.Transactions.Add(Transaction.CreateExpense(
            ledger.Id,
            account.Id,
            new DateOnly(2026, 12, 27),
            "Cafe, \"bar\"",
            1234,
            category.Id));
        var investment = Investment.Create(ledger.Id, "Fondo ejemplo", InvestmentKind.Fund);
        store.Investments.Add(investment);
        store.InvestmentValuations.Add(InvestmentValuation.Create(investment.Id, new DateOnly(2026, 12, 27), 150000));
        return store;
    }
}
