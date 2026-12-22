using Krakenar.Core.Contents;
using Krakenar.EntityFrameworkCore.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Krakenar.EntityFrameworkCore.Configurations;

internal sealed class UniqueIndexConfiguration : IEntityTypeConfiguration<UniqueIndexEntity>
{
  private const int KeyMaximumLength = 300; // NOTE(fpion): enough to hold a field definition ID, separator and field value.

  public void Configure(EntityTypeBuilder<UniqueIndexEntity> builder)
  {
    builder.ToTable(nameof(KrakenarContext.UniqueIndex), Schemas.Content);
    builder.HasKey(x => x.UniqueIndexId);

    builder.HasIndex(x => x.RealmId);
    builder.HasIndex(x => x.ContentTypeId);
    builder.HasIndex(x => x.ContentId);
    builder.HasIndex(x => x.LanguageId);
    builder.HasIndex(x => x.ContentLocaleId);
    builder.HasIndex(x => x.FieldTypeId);
    builder.HasIndex(x => x.FieldDefinitionId);
    builder.HasIndex(x => x.Status);
    builder.HasIndex(x => new { x.ContentLocaleId, x.FieldDefinitionId, x.Status }).IsUnique();
    builder.HasIndex(x => x.Key);
    builder.HasIndex(x => x.Value);
    builder.HasIndex(x => new { x.FieldDefinitionId, x.LanguageId, x.Status, x.ValueNormalized }).IsUnique();

    builder.Property(x => x.Status).HasMaxLength(byte.MaxValue).HasConversion(new EnumToStringConverter<ContentStatus>());
    builder.Property(x => x.Key).HasMaxLength(KeyMaximumLength);
    builder.Property(x => x.Value).HasMaxLength(UniqueIndexEntity.MaximumLength);
    builder.Property(x => x.ValueNormalized).HasMaxLength(UniqueIndexEntity.MaximumLength);

    builder.HasOne(x => x.Realm).WithMany()
      .HasPrincipalKey(x => x.RealmId).HasForeignKey(x => x.RealmId)
      .OnDelete(DeleteBehavior.Restrict);
    builder.HasOne(x => x.ContentType).WithMany()
      .HasPrincipalKey(x => x.ContentTypeId).HasForeignKey(x => x.ContentTypeId)
      .OnDelete(DeleteBehavior.Restrict);
    builder.HasOne(x => x.Content).WithMany()
      .HasPrincipalKey(x => x.ContentId).HasForeignKey(x => x.ContentId)
      .OnDelete(DeleteBehavior.Restrict);
    builder.HasOne(x => x.Language).WithMany()
      .HasPrincipalKey(x => x.LanguageId).HasForeignKey(x => x.LanguageId)
      .OnDelete(DeleteBehavior.Restrict);
    builder.HasOne(x => x.ContentLocale).WithMany()
      .HasPrincipalKey(x => x.ContentLocaleId).HasForeignKey(x => x.ContentLocaleId)
      .OnDelete(DeleteBehavior.Cascade);
    builder.HasOne(x => x.FieldType).WithMany()
      .HasPrincipalKey(x => x.FieldTypeId).HasForeignKey(x => x.FieldTypeId)
      .OnDelete(DeleteBehavior.Restrict);
    builder.HasOne(x => x.FieldDefinition).WithMany()
      .HasPrincipalKey(x => x.FieldDefinitionId).HasForeignKey(x => x.FieldDefinitionId)
      .OnDelete(DeleteBehavior.Cascade);
  }
}
