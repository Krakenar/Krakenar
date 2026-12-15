using Krakenar.Contracts.Actors;
using Krakenar.Core;
using Krakenar.Core.Actors;
using Krakenar.Core.Contacts;
using Krakenar.EntityFrameworkCore.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Krakenar.EntityFrameworkCore.Configurations;

internal sealed class ActorConfiguration : IEntityTypeConfiguration<ActorEntity>
{
  public void Configure(EntityTypeBuilder<ActorEntity> builder)
  {
    builder.ToTable(nameof(KrakenarContext.Actors), Schemas.Identity);
    builder.HasKey(x => x.ActorId);

    builder.HasIndex(x => x.Key).IsUnique();
    builder.HasIndex(x => new { x.RealmId, x.Type, x.Id }).IsUnique();

    builder.Property(x => x.Key).HasMaxLength(ActorId.MaximumLength);
    builder.Property(x => x.Type).HasMaxLength(byte.MaxValue).HasConversion(new EnumToStringConverter<ActorType>());
    builder.Property(x => x.DisplayName).HasMaxLength(DisplayName.MaximumLength);
    builder.Property(x => x.EmailAddress).HasMaxLength(Email.MaximumLength);
    builder.Property(x => x.PictureUrl).HasMaxLength(Url.MaximumLength);

    builder.HasOne(x => x.Realm).WithMany()
      .HasForeignKey(x => x.RealmId).HasPrincipalKey(x => x.RealmId)
      .OnDelete(DeleteBehavior.Restrict);
  }
}
