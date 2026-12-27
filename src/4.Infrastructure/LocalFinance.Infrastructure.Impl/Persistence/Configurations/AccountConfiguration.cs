using LocalFinance.Domain.Accounts;
using LocalFinance.Domain.Institutions;
using LocalFinance.Domain.Ledgers;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LocalFinance.Infrastructure.Impl.Persistence.Configurations;

internal sealed class AccountConfiguration : IEntityTypeConfiguration<Account>
{
    public void Configure(EntityTypeBuilder<Account> builder)
    {
        builder.ToTable("Accounts");
        builder.HasKey(account => account.Id);
        builder.Property(account => account.Name).HasMaxLength(Account.MaxNameLength).IsRequired();
        builder.Property(account => account.Type).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.HasOne<Ledger>()
            .WithMany()
            .HasForeignKey(account => account.LedgerId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Institution>()
            .WithMany()
            .HasForeignKey(account => account.InstitutionId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
