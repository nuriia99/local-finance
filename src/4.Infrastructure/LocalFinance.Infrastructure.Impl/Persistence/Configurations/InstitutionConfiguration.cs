using LocalFinance.Domain.Institutions;
using LocalFinance.Domain.Ledgers;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LocalFinance.Infrastructure.Impl.Persistence.Configurations;

internal sealed class InstitutionConfiguration : IEntityTypeConfiguration<Institution>
{
    public void Configure(EntityTypeBuilder<Institution> builder)
    {
        builder.ToTable("Institutions");
        builder.HasKey(institution => institution.Id);
        builder.Property(institution => institution.Name).HasMaxLength(Institution.MaxNameLength).IsRequired();
        builder.HasOne<Ledger>()
            .WithMany()
            .HasForeignKey(institution => institution.LedgerId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(institution => new { institution.LedgerId, institution.Name }).IsUnique();
    }
}
