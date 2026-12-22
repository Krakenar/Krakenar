using Krakenar.EntityFrameworkCore.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Krakenar.EntityFrameworkCore.Configurations;

internal sealed class ContentConfiguration : AggregateConfiguration<ContentEntity>, IEntityTypeConfiguration<ContentEntity>
{
  public override void Configure(EntityTypeBuilder<ContentEntity> builder)
  {
    base.Configure(builder);

    builder.ToTable(nameof(KrakenarContext.Contents), Schemas.Content);
    builder.HasKey(x => x.ContentId);

    builder.HasIndex(x => new { x.RealmId, x.Id }).IsUnique();
    builder.HasIndex(x => x.ContentTypeId);

    builder.HasOne(x => x.Realm).WithMany()
      .HasForeignKey(x => x.RealmId).HasPrincipalKey(x => x.RealmId)
      .OnDelete(DeleteBehavior.Restrict);
    builder.HasOne(x => x.ContentType).WithMany()
      .HasForeignKey(x => x.ContentTypeId).HasPrincipalKey(x => x.ContentTypeId)
      .OnDelete(DeleteBehavior.Restrict);
  }
}
