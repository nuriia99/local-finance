using System.Text.Json;
using System.Text.Json.Serialization;

namespace LocalFinance.Application.Impl.Export;

internal static class JsonExportBuilder
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() }
    };

    public static byte[] Build(ExportData data, DateTimeOffset exportedAt)
    {
        var document = new
        {
            exportedAt,
            profiles = data.Profiles
                .OrderBy(profile => profile.Name, StringComparer.OrdinalIgnoreCase)
                .Select(profile => new { profile.Id, profile.Name, profile.Kind, profile.CreatedAt }),
            ledgers = data.Ledgers
                .OrderBy(ledger => ledger.Name, StringComparer.OrdinalIgnoreCase)
                .Select(ledger => new { ledger.Id, ledger.Kind, ledger.Name, ledger.OwnerProfileId, ledger.CreatedAt }),
            jointMembers = data.JointMembers
                .Select(member => new { member.LedgerId, member.ProfileId, member.JoinedAt }),
            jointShares = data.JointShares
                .OrderBy(share => share.LedgerId)
                .ThenBy(share => share.ValidFrom)
                .Select(share => new { share.Id, share.LedgerId, share.ProfileId, share.ShareBasisPoints, share.ValidFrom, share.CreatedAt }),
            institutions = data.Institutions
                .OrderBy(institution => institution.Name, StringComparer.OrdinalIgnoreCase)
                .Select(institution => new { institution.Id, institution.LedgerId, institution.Name, institution.CreatedAt }),
            accounts = data.Accounts
                .OrderBy(account => account.Name, StringComparer.OrdinalIgnoreCase)
                .Select(account => new
                {
                    account.Id,
                    account.LedgerId,
                    account.InstitutionId,
                    account.Name,
                    account.Type,
                    account.OpeningBalanceCents,
                    account.CreatedAt
                }),
            categories = data.Categories
                .OrderBy(category => category.Name, StringComparer.OrdinalIgnoreCase)
                .Select(category => new { category.Id, category.LedgerId, category.Name, category.CreatedAt }),
            transactions = data.Transactions
                .OrderByDescending(transaction => transaction.Date)
                .ThenByDescending(transaction => transaction.CreatedAt)
                .Select(transaction => new
                {
                    transaction.Id,
                    transaction.LedgerId,
                    transaction.AccountId,
                    transaction.ImportBatchId,
                    transaction.Date,
                    transaction.Description,
                    transaction.AmountCents,
                    transaction.CategoryId,
                    transaction.CategorySource,
                    transaction.Kind,
                    transaction.TransferGroupId,
                    transaction.TransferKind,
                    transaction.AppliedRuleId,
                    transaction.CreatedAt
                }),
            importBatches = data.ImportBatches
                .OrderByDescending(batch => batch.ImportedAt)
                .Select(batch => new
                {
                    batch.Id,
                    batch.LedgerId,
                    batch.AccountId,
                    batch.InstitutionId,
                    batch.SourceSha256,
                    batch.ImportedAt,
                    batch.Status,
                    batch.ExtractedCount
                }),
            recurringPlans = data.RecurringPlans
                .OrderBy(plan => plan.Name, StringComparer.OrdinalIgnoreCase)
                .Select(plan => new
                {
                    plan.Id,
                    plan.LedgerId,
                    plan.Kind,
                    plan.Name,
                    plan.AmountCents,
                    plan.Cadence,
                    plan.DayOfMonth,
                    plan.NextDueDate,
                    plan.FromAccountId,
                    plan.ToAccountId,
                    plan.CategoryId,
                    plan.IsJointContribution,
                    plan.IsActive,
                    plan.StartDate,
                    plan.EndDate,
                    plan.CreatedAt
                }),
            categorizationRules = data.CategorizationRules
                .OrderBy(rule => rule.Name, StringComparer.OrdinalIgnoreCase)
                .Select(rule => new
                {
                    rule.Id,
                    rule.LedgerId,
                    rule.Name,
                    rule.MatchPattern,
                    rule.CategoryId,
                    rule.Priority,
                    rule.IsActive,
                    rule.MatchCount,
                    rule.ManualOverrideCount,
                    rule.CreatedAt
                }),
            ruleMatchMetrics = data.RuleMatchMetrics
                .OrderBy(metric => metric.Period)
                .Select(metric => new
                {
                    metric.Id,
                    metric.LedgerId,
                    metric.RuleId,
                    metric.Period,
                    metric.Matched,
                    metric.ManualOverrides
                }),
            investments = data.Investments
                .OrderBy(investment => investment.Name, StringComparer.OrdinalIgnoreCase)
                .Select(investment => new
                {
                    investment.Id,
                    investment.LedgerId,
                    investment.Kind,
                    investment.Name,
                    investment.CreatedAt
                }),
            investmentValuations = data.InvestmentValuations
                .OrderBy(valuation => valuation.Date)
                .Select(valuation => new
                {
                    valuation.Id,
                    valuation.InvestmentId,
                    valuation.Date,
                    valuation.ValueCents,
                    valuation.CreatedAt
                })
        };

        return JsonSerializer.SerializeToUtf8Bytes(document, JsonOptions);
    }
}
