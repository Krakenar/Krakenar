using Krakenar.Core;
using Krakenar.Core.Actors;
using Krakenar.Core.Realms;
using Krakenar.EntityFrameworkCore.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Krakenar.EntityFrameworkCore.Configurations;

internal sealed class RealmConfiguration : AggregateConfiguration<RealmEntity>, IEntityTypeConfiguration<RealmEntity>
{
  public override void Configure(EntityTypeBuilder<RealmEntity> builder)
  {
    base.Configure(builder);

    builder.ToTable(nameof(KrakenarContext.Realms), Schemas.Krakenar);
    builder.HasKey(x => x.RealmId);

    builder.HasIndex(x => x.Id).IsUnique();
    builder.HasIndex(x => x.UniqueSlug).IsUnique();
    builder.HasIndex(x => x.DisplayName);
    builder.HasIndex(x => x.SigningKeyChangedOn);

    builder.Property(x => x.UniqueSlug).HasMaxLength(Slug.MaximumLength);
    builder.Property(x => x.DisplayName).HasMaxLength(DisplayName.MaximumLength);
    builder.Property(x => x.Url).HasMaxLength(Url.MaximumLength);
    builder.Property(x => x.SigningKey).HasMaxLength(byte.MaxValue);
    builder.Property(x => x.SigningKeyChangedBy).HasMaxLength(ActorId.MaximumLength);
    builder.Property(x => x.AllowedUniqueNameCharacters).HasMaxLength(byte.MaxValue);
    builder.Property(x => x.PasswordHashingStrategy).HasMaxLength(byte.MaxValue);
  }
}
