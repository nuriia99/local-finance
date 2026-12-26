using LocalFinance.Domain.Ledgers;
using LocalFinance.Domain.Profiles;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LocalFinance.Infrastructure.Impl.Persistence.Configurations;

internal sealed class JointShareConfiguration : IEntityTypeConfiguration<JointShare>
{
    public void Configure(EntityTypeBuilder<JointShare> builder)
    {
        builder.ToTable("JointShares");
        builder.HasKey(share => share.Id);
        builder.HasOne<Ledger>()
            .WithMany()
            .HasForeignKey(share => share.LedgerId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Profile>()
            .WithMany()
            .HasForeignKey(share => share.ProfileId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(share => new { share.LedgerId, share.ProfileId, share.ValidFrom }).IsUnique();
    }
}
