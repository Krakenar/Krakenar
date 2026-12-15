using Krakenar.Core;
using Krakenar.EntityFrameworkCore.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Krakenar.EntityFrameworkCore.Configurations;

internal sealed class UserIdentifierConfiguration : IEntityTypeConfiguration<UserIdentifierEntity>
{
  public void Configure(EntityTypeBuilder<UserIdentifierEntity> builder)
  {
    builder.ToTable(nameof(KrakenarContext.UserIdentifiers), Schemas.Identity);
    builder.HasKey(x => x.UserIdentifierId);

    builder.HasIndex(x => new { x.RealmId, x.Key, x.Value }).IsUnique();
    builder.HasIndex(x => new { x.UserId, x.Key }).IsUnique();

    builder.Property(x => x.Key).HasMaxLength(Identifier.MaximumLength);
    builder.Property(x => x.Value).HasMaxLength(CustomIdentifierValue.MaximumLength);

    builder.HasOne(x => x.Realm).WithMany()
      .HasForeignKey(x => x.RealmId).HasPrincipalKey(x => x.RealmId)
      .OnDelete(DeleteBehavior.Restrict);
    builder.HasOne(x => x.User).WithMany(x => x.Identifiers)
      .HasForeignKey(x => x.UserId).HasPrincipalKey(x => x.UserId)
      .OnDelete(DeleteBehavior.Cascade);
  }
}
