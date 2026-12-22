using Krakenar.Core;
using Krakenar.Core.Fields;
using Krakenar.EntityFrameworkCore.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Krakenar.EntityFrameworkCore.Configurations;

internal sealed class FieldDefinitionConfiguration : IEntityTypeConfiguration<FieldDefinitionEntity>
{
  public void Configure(EntityTypeBuilder<FieldDefinitionEntity> builder)
  {
    builder.ToTable(nameof(KrakenarContext.FieldDefinitions), Schemas.Content);
    builder.HasKey(x => x.FieldDefinitionId);

    builder.HasIndex(x => new { x.ContentTypeId, x.Id }).IsUnique();
    builder.HasIndex(x => new { x.ContentTypeId, x.UniqueName }).IsUnique();
    builder.HasIndex(x => new { x.ContentTypeId, x.Order });
    builder.HasIndex(x => x.FieldTypeId);
    builder.HasIndex(x => x.UniqueName);
    builder.HasIndex(x => x.DisplayName);

    builder.Property(x => x.UniqueName).HasMaxLength(Identifier.MaximumLength);
    builder.Property(x => x
    .DisplayName).HasMaxLength(DisplayName.MaximumLength);
    builder.Property(x => x.Placeholder).HasMaxLength(Placeholder.MaximumLength);

    builder.HasOne(x => x.ContentType).WithMany(x => x.Fields)
      .HasForeignKey(x => x.ContentTypeId).HasPrincipalKey(x => x.ContentTypeId)
      .OnDelete(DeleteBehavior.Cascade);
    builder.HasOne(x => x.FieldType).WithMany()
      .HasForeignKey(x => x.FieldTypeId).HasPrincipalKey(x => x.FieldTypeId)
      .OnDelete(DeleteBehavior.Restrict);
  }
}
