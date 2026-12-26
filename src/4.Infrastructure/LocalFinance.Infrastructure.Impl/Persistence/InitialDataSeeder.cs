using LocalFinance.Domain.Categories;
using LocalFinance.Domain.Ledgers;
using LocalFinance.Domain.Profiles;

using Microsoft.EntityFrameworkCore;

namespace LocalFinance.Infrastructure.Impl.Persistence;

internal static class InitialDataSeeder
{
    public static async Task SeedAsync(LocalFinanceDbContext dbContext, CancellationToken cancellationToken)
    {
        if (await dbContext.Profiles.AnyAsync(cancellationToken))
        {
            return;
        }

        var personalProfile = Profile.CreateReal("Personal");
        var personalLedger = Ledger.CreatePersonal(personalProfile.Id);
        var demoProfile = Profile.CreateDemo();
        var demoLedger = Ledger.CreateDemo(demoProfile.Id);

        dbContext.Profiles.AddRange(personalProfile, demoProfile);
        dbContext.Ledgers.AddRange(personalLedger, demoLedger);
        dbContext.Categories.AddRange(
            Category.CreateDefaultInvestment(personalLedger.Id),
            Category.CreateDefaultInvestment(demoLedger.Id));

        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
