using LocalFinance.Domain.Categories;
using LocalFinance.Domain.Ledgers;
using LocalFinance.Domain.Rules;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LocalFinance.Infrastructure.Impl.Persistence.Configurations;

internal sealed class CategorizationRuleConfiguration : IEntityTypeConfiguration<CategorizationRule>
{
    public void Configure(EntityTypeBuilder<CategorizationRule> builder)
    {
        builder.ToTable("CategorizationRules");
        builder.HasKey(rule => rule.Id);
        builder.Property(rule => rule.Name).HasMaxLength(CategorizationRule.MaxNameLength).IsRequired();
        builder.Property(rule => rule.MatchPattern).HasMaxLength(CategorizationRule.MaxPatternLength).IsRequired();
        builder.HasOne<Ledger>()
            .WithMany()
            .HasForeignKey(rule => rule.LedgerId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Category>()
            .WithMany()
            .HasForeignKey(rule => rule.CategoryId)
            .OnDelete(DeleteBehavior.NoAction);
        builder.HasIndex(rule => new { rule.LedgerId, rule.Priority });
    }
}
