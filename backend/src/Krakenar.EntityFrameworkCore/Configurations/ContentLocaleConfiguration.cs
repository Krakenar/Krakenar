using Krakenar.Core;
using Krakenar.EntityFrameworkCore.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Krakenar.EntityFrameworkCore.Configurations;

internal sealed class ContentLocaleConfiguration : IEntityTypeConfiguration<ContentLocaleEntity>
{
  public void Configure(EntityTypeBuilder<ContentLocaleEntity> builder)
  {
    builder.ToTable(nameof(KrakenarContext.ContentLocales), Schemas.Content);
    builder.HasKey(x => x.ContentLocaleId);

    builder.HasIndex(x => new { x.ContentId, x.LanguageId }).IsUnique();
    builder.HasIndex(x => x.LanguageId);
    builder.HasIndex(x => x.UniqueName);
    builder.HasIndex(x => new { x.ContentTypeId, x.LanguageId, x.UniqueNameNormalized }).IsUnique();
    builder.HasIndex(x => x.DisplayName);
    builder.HasIndex(x => x.CreatedOn);
    builder.HasIndex(x => x.UpdatedOn);

    builder.Property(x => x.UniqueName).HasMaxLength(UniqueName.MaximumLength);
    builder.Property(x => x.UniqueNameNormalized).HasMaxLength(UniqueName.MaximumLength);
    builder.Property(x => x.DisplayName).HasMaxLength(DisplayName.MaximumLength);

    builder.HasOne(x => x.ContentType).WithMany()
      .HasForeignKey(x => x.ContentTypeId).HasPrincipalKey(x => x.ContentTypeId)
      .OnDelete(DeleteBehavior.Restrict);
    builder.HasOne(x => x.Content).WithMany(x => x.Locales)
      .HasForeignKey(x => x.ContentId).HasPrincipalKey(x => x.ContentId)
      .OnDelete(DeleteBehavior.Cascade);
    builder.HasOne(x => x.Language).WithMany()
      .HasForeignKey(x => x.LanguageId).HasPrincipalKey(x => x.LanguageId)
      .OnDelete(DeleteBehavior.Restrict);
  }
}
