using Krakenar.Contracts.Fields;
using Krakenar.Core;
using Krakenar.EntityFrameworkCore.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Krakenar.EntityFrameworkCore.Configurations;

internal sealed class FieldTypeConfiguration : AggregateConfiguration<FieldTypeEntity>, IEntityTypeConfiguration<FieldTypeEntity>
{
  public override void Configure(EntityTypeBuilder<FieldTypeEntity> builder)
  {
    base.Configure(builder);

    builder.ToTable(nameof(KrakenarContext.FieldTypes), Schemas.Content);
    builder.HasKey(x => x.FieldTypeId);

    builder.HasIndex(x => new { x.RealmId, x.Id }).IsUnique();
    builder.HasIndex(x => x.UniqueName);
    builder.HasIndex(x => new { x.RealmId, x.UniqueNameNormalized }).IsUnique();
    builder.HasIndex(x => x.DisplayName);
    builder.HasIndex(x => x.DataType);

    builder.Property(x => x.UniqueName).HasMaxLength(UniqueName.MaximumLength);
    builder.Property(x => x.UniqueNameNormalized).HasMaxLength(UniqueName.MaximumLength);
    builder.Property(x => x.DisplayName).HasMaxLength(DisplayName.MaximumLength);
    builder.Property(x => x.DataType).HasMaxLength(byte.MaxValue).HasConversion(new EnumToStringConverter<DataType>());

    builder.HasOne(x => x.Realm).WithMany()
      .HasForeignKey(x => x.RealmId).HasPrincipalKey(x => x.RealmId)
      .OnDelete(DeleteBehavior.Restrict);
  }
}
