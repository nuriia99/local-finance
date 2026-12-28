using LocalFinance.Application.Contracts.Backup;
using LocalFinance.Application.Contracts.Pdf;
using LocalFinance.Application.Contracts.Storage;
using LocalFinance.Application.Contracts.Suggestions;
using LocalFinance.Domain.RepositoryContracts;
using LocalFinance.Infrastructure.Impl.Backup;
using LocalFinance.Infrastructure.Impl.Llm;
using LocalFinance.Infrastructure.Impl.Pdf;
using LocalFinance.Infrastructure.Impl.Persistence;
using LocalFinance.Infrastructure.Impl.Repositories;
using LocalFinance.Infrastructure.Impl.Storage;

using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace LocalFinance.Infrastructure.Impl;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var localApplicationData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        var dataDirectory = LocalStoragePathResolver.ResolveDataDirectory(
            configuration["LocalFinance:DataDirectory"],
            localApplicationData);
        var databasePath = Path.Combine(dataDirectory, "localfinance.db");
        var connectionString = new SqliteConnectionStringBuilder { DataSource = databasePath }.ToString();

        services.Configure<LocalStorageOptions>(options =>
        {
            options.DataDirectory = dataDirectory;
            options.DatabasePath = databasePath;
        });

        var workerPath = configuration["LocalFinance:PdfWorkerPath"];
        if (string.IsNullOrWhiteSpace(workerPath))
        {
            workerPath = Path.Combine(AppContext.BaseDirectory, "pdfworker", "LocalFinance.Tools.PdfWorker.exe");
        }

        services.Configure<PdfWorkerOptions>(options => options.ExecutablePath = workerPath);
        services.Configure<LocalLlmOptions>(options =>
        {
            options.Endpoint = configuration["LocalFinance:Llm:Endpoint"] ?? options.Endpoint;
            options.Model = configuration["LocalFinance:Llm:Model"] ?? options.Model;
        });
        services.AddScoped<ICategorySuggestionModel, LocalLlmCategorySuggestionModel>();

        services.AddDbContext<LocalFinanceDbContext>(options => options.UseSqlite(connectionString));
        services.AddScoped<IProfileRepository, ProfileRepository>();
        services.AddScoped<ILedgerRepository, LedgerRepository>();
        services.AddScoped<IJointLedgerRepository, JointLedgerRepository>();
        services.AddScoped<IAccountRepository, AccountRepository>();
        services.AddScoped<IInstitutionRepository, InstitutionRepository>();
        services.AddScoped<ICategoryRepository, CategoryRepository>();
        services.AddScoped<ITransactionRepository, TransactionRepository>();
        services.AddScoped<IImportBatchRepository, ImportBatchRepository>();
        services.AddScoped<IRecurringPlanRepository, RecurringPlanRepository>();
        services.AddScoped<ICategorizationRuleRepository, CategorizationRuleRepository>();
        services.AddScoped<IRuleMatchMetricRepository, RuleMatchMetricRepository>();
        services.AddScoped<IInvestmentRepository, InvestmentRepository>();
        services.AddScoped<IInvestmentValuationRepository, InvestmentValuationRepository>();
        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddScoped<IStorageUsageProvider, DirectoryStorageUsageProvider>();
        services.AddScoped<IBackupService>(provider =>
        {
            var storage = provider.GetRequiredService<IOptions<LocalStorageOptions>>().Value;
            var paths = new BackupPaths(storage);
            return new BackupService(
                paths,
                new BackupFileStore(paths),
                new BackupStateStore(paths),
                new BackupKeyStore(paths),
                new SqliteBackupDatabase(paths),
                provider.GetRequiredService<IStorageLimitService>(),
                provider.GetRequiredService<ILogger<BackupService>>());
        });
        services.AddScoped<IPdfLayoutExtractor, PdfWorkerLayoutExtractor>();
        services.AddHostedService<DatabaseInitializer>();
        services.AddHostedService<AutomaticBackupService>();

        return services;
    }
}
