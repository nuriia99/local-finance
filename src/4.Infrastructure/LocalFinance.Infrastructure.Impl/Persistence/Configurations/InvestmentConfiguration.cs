using LocalFinance.Domain.Investments;
using LocalFinance.Domain.Ledgers;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LocalFinance.Infrastructure.Impl.Persistence.Configurations;

internal sealed class InvestmentConfiguration : IEntityTypeConfiguration<Investment>
{
    public void Configure(EntityTypeBuilder<Investment> builder)
    {
        builder.ToTable("Investments");
        builder.HasKey(investment => investment.Id);
        builder.Property(investment => investment.Name).HasMaxLength(Investment.MaxNameLength).IsRequired();
        builder.Property(investment => investment.Kind).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.HasOne<Ledger>()
            .WithMany()
            .HasForeignKey(investment => investment.LedgerId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(investment => new { investment.LedgerId, investment.Name }).IsUnique();
    }
}
