using LocalFinance.Domain.Investments;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LocalFinance.Infrastructure.Impl.Persistence.Configurations;

internal sealed class InvestmentValuationConfiguration : IEntityTypeConfiguration<InvestmentValuation>
{
    public void Configure(EntityTypeBuilder<InvestmentValuation> builder)
    {
        builder.ToTable("InvestmentValuations");
        builder.HasKey(valuation => valuation.Id);
        builder.HasOne<Investment>()
            .WithMany()
            .HasForeignKey(valuation => valuation.InvestmentId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(valuation => new { valuation.InvestmentId, valuation.Date });
    }
}
