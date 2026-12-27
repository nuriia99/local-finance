using LocalFinance.Domain.Accounts;
using LocalFinance.Domain.Categories;
using LocalFinance.Domain.Ledgers;
using LocalFinance.Domain.Recurring;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LocalFinance.Infrastructure.Impl.Persistence.Configurations;

internal sealed class RecurringPlanConfiguration : IEntityTypeConfiguration<RecurringPlan>
{
    public void Configure(EntityTypeBuilder<RecurringPlan> builder)
    {
        builder.ToTable("RecurringPlans");
        builder.HasKey(plan => plan.Id);
        builder.Property(plan => plan.Name).HasMaxLength(RecurringPlan.MaxNameLength).IsRequired();
        builder.Property(plan => plan.Kind).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(plan => plan.Cadence).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.HasOne<Ledger>()
            .WithMany()
            .HasForeignKey(plan => plan.LedgerId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Account>()
            .WithMany()
            .HasForeignKey(plan => plan.FromAccountId)
            .OnDelete(DeleteBehavior.NoAction);
        builder.HasOne<Account>()
            .WithMany()
            .HasForeignKey(plan => plan.ToAccountId)
            .OnDelete(DeleteBehavior.NoAction);
        builder.HasOne<Category>()
            .WithMany()
            .HasForeignKey(plan => plan.CategoryId)
            .OnDelete(DeleteBehavior.NoAction);
        builder.HasIndex(plan => new { plan.LedgerId, plan.IsActive, plan.NextDueDate });
    }
}
