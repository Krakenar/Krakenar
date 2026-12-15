using Krakenar.Core.Actors;
using Krakenar.EntityFrameworkCore.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Krakenar.EntityFrameworkCore.Configurations;

internal sealed class SessionConfiguration : AggregateConfiguration<SessionEntity>, IEntityTypeConfiguration<SessionEntity>
{
  public override void Configure(EntityTypeBuilder<SessionEntity> builder)
  {
    base.Configure(builder);

    builder.ToTable(nameof(KrakenarContext.Sessions), Schemas.Identity);
    builder.HasKey(x => x.SessionId);

    builder.HasIndex(x => new { x.RealmId, x.Id }).IsUnique();
    builder.HasIndex(x => x.UserId);
    builder.HasIndex(x => x.IsPersistent);
    builder.HasIndex(x => x.IsActive);
    builder.HasIndex(x => x.SignedOutOn);

    builder.Property(x => x.SecretHash).HasMaxLength(byte.MaxValue);
    builder.Property(x => x.SignedOutBy).HasMaxLength(ActorId.MaximumLength);

    builder.HasOne(x => x.Realm).WithMany()
      .HasForeignKey(x => x.RealmId).HasPrincipalKey(x => x.RealmId)
      .OnDelete(DeleteBehavior.Restrict);
    builder.HasOne(x => x.User).WithMany()
      .HasForeignKey(x => x.UserId).HasPrincipalKey(x => x.UserId)
      .OnDelete(DeleteBehavior.Restrict);
  }
}
