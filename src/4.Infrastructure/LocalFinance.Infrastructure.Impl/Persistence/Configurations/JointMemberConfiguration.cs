using LocalFinance.Domain.Ledgers;
using LocalFinance.Domain.Profiles;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LocalFinance.Infrastructure.Impl.Persistence.Configurations;

internal sealed class JointMemberConfiguration : IEntityTypeConfiguration<JointMember>
{
    public void Configure(EntityTypeBuilder<JointMember> builder)
    {
        builder.ToTable("JointMembers");
        builder.HasKey(member => new { member.LedgerId, member.ProfileId });
        builder.HasOne<Ledger>()
            .WithMany()
            .HasForeignKey(member => member.LedgerId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Profile>()
            .WithMany()
            .HasForeignKey(member => member.ProfileId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
