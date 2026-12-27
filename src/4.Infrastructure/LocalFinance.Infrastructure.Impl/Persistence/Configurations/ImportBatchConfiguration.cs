using LocalFinance.Domain.Accounts;
using LocalFinance.Domain.Imports;
using LocalFinance.Domain.Institutions;
using LocalFinance.Domain.Ledgers;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LocalFinance.Infrastructure.Impl.Persistence.Configurations;

internal sealed class ImportBatchConfiguration : IEntityTypeConfiguration<ImportBatch>
{
    public void Configure(EntityTypeBuilder<ImportBatch> builder)
    {
        builder.ToTable("ImportBatches");
        builder.HasKey(batch => batch.Id);
        builder.Property(batch => batch.SourceSha256).HasMaxLength(64).IsRequired();
        builder.Property(batch => batch.Status).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.HasOne<Ledger>()
            .WithMany()
            .HasForeignKey(batch => batch.LedgerId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Account>()
            .WithMany()
            .HasForeignKey(batch => batch.AccountId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Institution>()
            .WithMany()
            .HasForeignKey(batch => batch.InstitutionId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(batch => new { batch.LedgerId, batch.SourceSha256 }).IsUnique();
    }
}
