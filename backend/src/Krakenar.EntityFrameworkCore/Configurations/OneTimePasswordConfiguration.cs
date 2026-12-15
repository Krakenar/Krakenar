using Krakenar.EntityFrameworkCore.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Krakenar.EntityFrameworkCore.Configurations;

internal sealed class OneTimePasswordConfiguration : AggregateConfiguration<OneTimePasswordEntity>, IEntityTypeConfiguration<OneTimePasswordEntity>
{
  public override void Configure(EntityTypeBuilder<OneTimePasswordEntity> builder)
  {
    base.Configure(builder);

    builder.ToTable(nameof(KrakenarContext.OneTimePasswords), Schemas.Identity);
    builder.HasKey(x => x.OneTimePasswordId);

    builder.HasIndex(x => new { x.RealmId, x.Id }).IsUnique();
    builder.HasIndex(x => x.UserId);

    builder.Property(x => x.PasswordHash).HasMaxLength(byte.MaxValue);

    builder.HasOne(x => x.Realm).WithMany()
      .HasForeignKey(x => x.RealmId).HasPrincipalKey(x => x.RealmId)
      .OnDelete(DeleteBehavior.Restrict);
    builder.HasOne(x => x.User).WithMany()
      .HasForeignKey(x => x.UserId).HasPrincipalKey(x => x.UserId)
      .OnDelete(DeleteBehavior.Restrict);
  }
}
