using LocalFinance.Domain.Categories;
using LocalFinance.Domain.Ledgers;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LocalFinance.Infrastructure.Impl.Persistence.Configurations;

internal sealed class CategoryConfiguration : IEntityTypeConfiguration<Category>
{
    public void Configure(EntityTypeBuilder<Category> builder)
    {
        builder.ToTable("Categories");
        builder.HasKey(category => category.Id);
        builder.Property(category => category.Name).HasMaxLength(Category.MaxNameLength).IsRequired();
        builder.HasOne<Ledger>()
            .WithMany()
            .HasForeignKey(category => category.LedgerId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(category => new { category.LedgerId, category.Name }).IsUnique();
    }
}
