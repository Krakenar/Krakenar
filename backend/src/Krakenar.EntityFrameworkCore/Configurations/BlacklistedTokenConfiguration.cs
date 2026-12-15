using Krakenar.EntityFrameworkCore.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Krakenar.EntityFrameworkCore.Configurations;

internal sealed class BlacklistedTokenConfiguration : IEntityTypeConfiguration<BlacklistedTokenEntity>
{
  public void Configure(EntityTypeBuilder<BlacklistedTokenEntity> builder)
  {
    builder.ToTable(nameof(KrakenarContext.TokenBlacklist), Schemas.Identity);
    builder.HasKey(x => x.BlacklistedTokenId);

    builder.HasIndex(x => x.TokenId).IsUnique();
    builder.HasIndex(x => x.ExpiresOn);

    builder.Property(x => x.TokenId).HasMaxLength(byte.MaxValue);
  }
}
