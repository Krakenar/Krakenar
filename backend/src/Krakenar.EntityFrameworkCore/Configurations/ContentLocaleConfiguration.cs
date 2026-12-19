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

    #region TODO(fpion): refactor
    builder.HasIndex(x => new { x.ContentTypeId, x.UniqueNameNormalized })
      .IsUnique()
      .HasFilter("\"LanguageId\" IS NULL");
    builder.HasIndex(x => new { x.ContentTypeId, x.LanguageId, x.UniqueNameNormalized })
      .IsUnique()
      .HasFilter("\"LanguageId\" IS NOT NULL");
    #endregion
    builder.HasIndex(x => x.UniqueName);
    builder.HasIndex(x => x.DisplayName);

    builder.Property(x => x.UniqueName).HasMaxLength(UniqueName.MaximumLength);
    builder.Property(x => x.UniqueNameNormalized).HasMaxLength(UniqueName.MaximumLength);
    builder.Property(x => x.DisplayName).HasMaxLength(DisplayName.MaximumLength);

    builder.HasOne(x => x.Content).WithMany(x => x.Locales)
      .HasForeignKey(x => x.ContentId).HasPrincipalKey(x => x.ContentId)
      .OnDelete(DeleteBehavior.Cascade);
    builder.HasOne(x => x.Language).WithMany()
      .HasForeignKey(x => x.LanguageId).HasPrincipalKey(x => x.LanguageId)
      .OnDelete(DeleteBehavior.Restrict);
  }
}
