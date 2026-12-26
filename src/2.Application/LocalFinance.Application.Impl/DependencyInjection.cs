using LocalFinance.Application.Contracts.Dashboard;
using LocalFinance.Application.Contracts.Finance;
using LocalFinance.Application.Contracts.Ledgers;
using LocalFinance.Application.Contracts.Profiles;
using LocalFinance.Application.Impl.Dashboard;
using LocalFinance.Application.Impl.Finance;
using LocalFinance.Application.Impl.Ledgers;
using LocalFinance.Application.Impl.Profiles;

using Microsoft.Extensions.DependencyInjection;

namespace LocalFinance.Application.Impl;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<IProfileService, ProfileService>();
        services.AddScoped<ILedgerService, LedgerService>();
        services.AddScoped<IInstitutionService, InstitutionService>();
        services.AddScoped<IAccountService, AccountService>();
        services.AddScoped<ICategoryService, CategoryService>();
        services.AddScoped<ITransactionService, TransactionService>();
        services.AddScoped<IDashboardService, DashboardService>();
        return services;
    }
}
