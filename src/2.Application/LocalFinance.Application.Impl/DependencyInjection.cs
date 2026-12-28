using LocalFinance.Application.Contracts.Dashboard;
using LocalFinance.Application.Contracts.Export;
using LocalFinance.Application.Contracts.Finance;
using LocalFinance.Application.Contracts.Imports;
using LocalFinance.Application.Contracts.Investments;
using LocalFinance.Application.Contracts.Ledgers;
using LocalFinance.Application.Contracts.Pdf;
using LocalFinance.Application.Contracts.Profiles;
using LocalFinance.Application.Contracts.Recurring;
using LocalFinance.Application.Contracts.Rules;
using LocalFinance.Application.Contracts.Storage;
using LocalFinance.Application.Contracts.Suggestions;
using LocalFinance.Application.Impl.Dashboard;
using LocalFinance.Application.Impl.Export;
using LocalFinance.Application.Impl.Finance;
using LocalFinance.Application.Impl.Imports;
using LocalFinance.Application.Impl.Investments;
using LocalFinance.Application.Impl.Ledgers;
using LocalFinance.Application.Impl.Pdf;
using LocalFinance.Application.Impl.Profiles;
using LocalFinance.Application.Impl.Recurring;
using LocalFinance.Application.Impl.Rules;
using LocalFinance.Application.Impl.Storage;
using LocalFinance.Application.Impl.Suggestions;

using Microsoft.Extensions.DependencyInjection;

namespace LocalFinance.Application.Impl;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<IProfileService, ProfileService>();
        services.AddScoped<ILedgerService, LedgerService>();
        services.AddScoped<JointLedgerValidator>();
        services.AddScoped<IInstitutionService, InstitutionService>();
        services.AddScoped<IAccountService, AccountService>();
        services.AddScoped<ICategoryService, CategoryService>();
        services.AddScoped<ITransactionService, TransactionService>();
        services.AddScoped<TransferValidator>();
        services.AddScoped<IDashboardService, DashboardService>();
        services.AddScoped<IPdfStatementExtractor, AutomaticStatementExtractor>();
        services.AddSingleton<ImportPreviewStore>();
        services.AddScoped<ImportPreviewStore>();
        services.AddScoped<PdfImportPreviewer>();
        services.AddScoped<PdfImportConfirmer>();
        services.AddScoped<IPdfImportService, PdfImportService>();
        services.AddScoped<IUpdateStatusService, UpdateStatusService>();
        services.AddScoped<CategorySuggestionDataLoader>();
        services.AddScoped<CategorySuggestionAccepter>();
        services.AddScoped<ICategorySuggestionService, CategorySuggestionService>();
        services.AddScoped<RecurringCandidateService>();
        services.AddScoped<RecurringPlanValidator>();
        services.AddScoped<IRecurringPlanService, RecurringPlanService>();
        services.AddScoped<RuleMatchRecorder>();
        services.AddScoped<CategorizationRuleApplier>();
        services.AddScoped<ICategorizationRuleService, CategorizationRuleService>();
        services.AddScoped<ITransactionCategoryService, TransactionCategoryService>();
        services.AddScoped<ExportDataLoader>();
        services.AddScoped<IExportService, ExportService>();
        services.AddScoped<IStorageLimitService, StorageLimitService>();
        services.AddScoped<IInvestmentService, InvestmentService>();
        return services;
    }
}
