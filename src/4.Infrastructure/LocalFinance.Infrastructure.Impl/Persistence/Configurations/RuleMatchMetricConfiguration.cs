using LocalFinance.Domain.Ledgers;
using LocalFinance.Domain.Rules;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LocalFinance.Infrastructure.Impl.Persistence.Configurations;

internal sealed class RuleMatchMetricConfiguration : IEntityTypeConfiguration<RuleMatchMetric>
{
    public void Configure(EntityTypeBuilder<RuleMatchMetric> builder)
    {
        builder.ToTable("RuleMatchMetrics");
        builder.HasKey(metric => metric.Id);
        builder.Property(metric => metric.Period).HasMaxLength(RuleMatchMetric.PeriodLength).IsRequired();
        builder.HasOne<Ledger>()
            .WithMany()
            .HasForeignKey(metric => metric.LedgerId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<CategorizationRule>()
            .WithMany()
            .HasForeignKey(metric => metric.RuleId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(metric => new { metric.RuleId, metric.Period }).IsUnique();
    }
}
