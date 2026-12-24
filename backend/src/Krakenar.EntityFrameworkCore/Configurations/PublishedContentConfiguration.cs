using Krakenar.Core;
using Krakenar.Core.Actors;
using Krakenar.EntityFrameworkCore.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Krakenar.EntityFrameworkCore.Configurations;

internal sealed class PublishedContentConfiguration : IEntityTypeConfiguration<PublishedContentEntity>
{
  public void Configure(EntityTypeBuilder<PublishedContentEntity> builder)
  {
    builder.ToTable(nameof(KrakenarContext.PublishedContents), Schemas.Content);
    builder.HasKey(x => x.ContentLocaleId);

    builder.HasIndex(x => new { x.ContentId, x.LanguageId }).IsUnique();
    builder.HasIndex(x => x.LanguageId);
    builder.HasIndex(x => x.UniqueName);
    builder.HasIndex(x => new { x.ContentTypeId, x.LanguageId, x.UniqueNameNormalized }).IsUnique();
    builder.HasIndex(x => x.DisplayName);
    builder.HasIndex(x => x.PublishedOn);

    builder.Property(x => x.UniqueName).HasMaxLength(UniqueName.MaximumLength);
    builder.Property(x => x.UniqueNameNormalized).HasMaxLength(UniqueName.MaximumLength);
    builder.Property(x => x.DisplayName).HasMaxLength(DisplayName.MaximumLength);
    builder.Property(x => x.PublishedBy).HasMaxLength(ActorId.MaximumLength);

    builder.HasOne(x => x.ContentLocale).WithOne(x => x.PublishedContent)
      .HasPrincipalKey<ContentLocaleEntity>(x => x.ContentLocaleId)
      .HasForeignKey<PublishedContentEntity>(x => x.ContentLocaleId)
      .OnDelete(DeleteBehavior.Cascade);
    builder.HasOne(x => x.ContentType).WithMany()
      .HasForeignKey(x => x.ContentTypeId).HasPrincipalKey(x => x.ContentTypeId)
      .OnDelete(DeleteBehavior.Restrict);
    builder.HasOne(x => x.Content).WithMany()
      .HasForeignKey(x => x.ContentId).HasPrincipalKey(x => x.ContentId)
      .OnDelete(DeleteBehavior.Restrict);
    builder.HasOne(x => x.Language).WithMany()
      .HasForeignKey(x => x.LanguageId).HasPrincipalKey(x => x.LanguageId)
      .OnDelete(DeleteBehavior.Restrict);
  }
}
