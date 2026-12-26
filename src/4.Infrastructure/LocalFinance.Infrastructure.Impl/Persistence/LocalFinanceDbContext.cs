using LocalFinance.Domain.Accounts;
using LocalFinance.Domain.Categories;
using LocalFinance.Domain.Institutions;
using LocalFinance.Domain.Ledgers;
using LocalFinance.Domain.Profiles;
using LocalFinance.Domain.Transactions;

using Microsoft.EntityFrameworkCore;

namespace LocalFinance.Infrastructure.Impl.Persistence;

public sealed class LocalFinanceDbContext(DbContextOptions<LocalFinanceDbContext> options) : DbContext(options)
{
    public DbSet<Profile> Profiles => Set<Profile>();

    public DbSet<Ledger> Ledgers => Set<Ledger>();

    public DbSet<JointMember> JointMembers => Set<JointMember>();

    public DbSet<JointShare> JointShares => Set<JointShare>();

    public DbSet<Institution> Institutions => Set<Institution>();

    public DbSet<Account> Accounts => Set<Account>();

    public DbSet<Category> Categories => Set<Category>();

    public DbSet<Transaction> Transactions => Set<Transaction>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Profile>(entity =>
        {
            entity.ToTable("Profiles");
            entity.HasKey(profile => profile.Id);
            entity.Property(profile => profile.Name).HasMaxLength(Profile.MaxNameLength).IsRequired();
            entity.Property(profile => profile.Kind).HasConversion<string>().HasMaxLength(20).IsRequired();
            entity.HasIndex(profile => profile.Name).IsUnique();
        });

        modelBuilder.Entity<Ledger>(entity =>
        {
            entity.ToTable("Ledgers");
            entity.HasKey(ledger => ledger.Id);
            entity.Property(ledger => ledger.Name).HasMaxLength(Ledger.MaxNameLength).IsRequired();
            entity.Property(ledger => ledger.Kind).HasConversion<string>().HasMaxLength(20).IsRequired();
            entity.HasOne<Profile>()
                .WithMany()
                .HasForeignKey(ledger => ledger.OwnerProfileId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<JointMember>(entity =>
        {
            entity.ToTable("JointMembers");
            entity.HasKey(member => new { member.LedgerId, member.ProfileId });
            entity.HasOne<Ledger>()
                .WithMany()
                .HasForeignKey(member => member.LedgerId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne<Profile>()
                .WithMany()
                .HasForeignKey(member => member.ProfileId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<JointShare>(entity =>
        {
            entity.ToTable("JointShares");
            entity.HasKey(share => share.Id);
            entity.HasOne<Ledger>()
                .WithMany()
                .HasForeignKey(share => share.LedgerId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne<Profile>()
                .WithMany()
                .HasForeignKey(share => share.ProfileId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasIndex(share => new { share.LedgerId, share.ProfileId, share.ValidFrom }).IsUnique();
        });

        modelBuilder.Entity<Institution>(entity =>
        {
            entity.ToTable("Institutions");
            entity.HasKey(institution => institution.Id);
            entity.Property(institution => institution.Name).HasMaxLength(Institution.MaxNameLength).IsRequired();
            entity.HasOne<Ledger>()
                .WithMany()
                .HasForeignKey(institution => institution.LedgerId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasIndex(institution => new { institution.LedgerId, institution.Name }).IsUnique();
        });

        modelBuilder.Entity<Account>(entity =>
        {
            entity.ToTable("Accounts");
            entity.HasKey(account => account.Id);
            entity.Property(account => account.Name).HasMaxLength(Account.MaxNameLength).IsRequired();
            entity.Property(account => account.Type).HasConversion<string>().HasMaxLength(20).IsRequired();
            entity.HasOne<Ledger>()
                .WithMany()
                .HasForeignKey(account => account.LedgerId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne<Institution>()
                .WithMany()
                .HasForeignKey(account => account.InstitutionId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<Category>(entity =>
        {
            entity.ToTable("Categories");
            entity.HasKey(category => category.Id);
            entity.Property(category => category.Name).HasMaxLength(Category.MaxNameLength).IsRequired();
            entity.HasOne<Ledger>()
                .WithMany()
                .HasForeignKey(category => category.LedgerId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasIndex(category => new { category.LedgerId, category.Name }).IsUnique();
        });

        modelBuilder.Entity<Transaction>(entity =>
        {
            entity.ToTable("Transactions");
            entity.HasKey(transaction => transaction.Id);
            entity.Property(transaction => transaction.Description).HasMaxLength(Transaction.MaxDescriptionLength).IsRequired();
            entity.Property(transaction => transaction.Kind).HasConversion<string>().HasMaxLength(20).IsRequired();
            entity.Property(transaction => transaction.TransferKind).HasConversion<string>().HasMaxLength(30);
            entity.HasOne<Ledger>()
                .WithMany()
                .HasForeignKey(transaction => transaction.LedgerId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne<Account>()
                .WithMany()
                .HasForeignKey(transaction => transaction.AccountId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne<Category>()
                .WithMany()
                .HasForeignKey(transaction => transaction.CategoryId)
                .OnDelete(DeleteBehavior.SetNull);
            entity.HasIndex(transaction => new { transaction.LedgerId, transaction.Date });
            entity.HasIndex(transaction => new { transaction.AccountId, transaction.Date });
        });
    }
}
