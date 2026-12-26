using LocalFinance.Domain.Ledgers;
using LocalFinance.Domain.Profiles;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LocalFinance.Infrastructure.Impl.Persistence.Configurations;

internal sealed class LedgerConfiguration : IEntityTypeConfiguration<Ledger>
{
    public void Configure(EntityTypeBuilder<Ledger> builder)
    {
        builder.ToTable("Ledgers");
        builder.HasKey(ledger => ledger.Id);
        builder.Property(ledger => ledger.Name).HasMaxLength(Ledger.MaxNameLength).IsRequired();
        builder.Property(ledger => ledger.Kind).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.HasOne<Profile>()
            .WithMany()
            .HasForeignKey(ledger => ledger.OwnerProfileId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
