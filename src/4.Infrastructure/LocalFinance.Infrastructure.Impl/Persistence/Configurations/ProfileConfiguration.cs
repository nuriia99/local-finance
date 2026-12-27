using LocalFinance.Domain.Profiles;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LocalFinance.Infrastructure.Impl.Persistence.Configurations;

internal sealed class ProfileConfiguration : IEntityTypeConfiguration<Profile>
{
    public void Configure(EntityTypeBuilder<Profile> builder)
    {
        builder.ToTable("Profiles");
        builder.HasKey(profile => profile.Id);
        builder.Property(profile => profile.Name).HasMaxLength(Profile.MaxNameLength).IsRequired();
        builder.Property(profile => profile.Kind).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.HasIndex(profile => profile.Name).IsUnique();
    }
}
