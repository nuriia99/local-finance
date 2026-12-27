using LocalFinance.Domain.Accounts;
using LocalFinance.Domain.Categories;
using LocalFinance.Domain.Imports;
using LocalFinance.Domain.Ledgers;
using LocalFinance.Domain.Transactions;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LocalFinance.Infrastructure.Impl.Persistence.Configurations;

internal sealed class TransactionConfiguration : IEntityTypeConfiguration<Transaction>
{
    public void Configure(EntityTypeBuilder<Transaction> builder)
    {
        builder.ToTable("Transactions");
        builder.HasKey(transaction => transaction.Id);
        builder.Property(transaction => transaction.Description).HasMaxLength(Transaction.MaxDescriptionLength).IsRequired();
        builder.Property(transaction => transaction.Kind).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(transaction => transaction.TransferKind).HasConversion<string>().HasMaxLength(30);
        builder.Property(transaction => transaction.CategorySource).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.HasOne<Ledger>()
            .WithMany()
            .HasForeignKey(transaction => transaction.LedgerId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Account>()
            .WithMany()
            .HasForeignKey(transaction => transaction.AccountId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Category>()
            .WithMany()
            .HasForeignKey(transaction => transaction.CategoryId)
            .OnDelete(DeleteBehavior.SetNull);
        builder.HasOne<ImportBatch>()
            .WithMany()
            .HasForeignKey(transaction => transaction.ImportBatchId)
            .OnDelete(DeleteBehavior.SetNull);
        builder.HasIndex(transaction => new { transaction.LedgerId, transaction.Date });
        builder.HasIndex(transaction => new { transaction.AccountId, transaction.Date });
    }
}
