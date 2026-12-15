using Krakenar.EntityFrameworkCore.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Krakenar.EntityFrameworkCore.Configurations;

internal sealed class ApiKeyRoleConfiguration : IEntityTypeConfiguration<ApiKeyRoleEntity>
{
  public void Configure(EntityTypeBuilder<ApiKeyRoleEntity> builder)
  {
    builder.ToTable(nameof(KrakenarContext.ApiKeyRoles), Schemas.Identity);
    builder.HasKey(x => new { x.ApiKeyId, x.RoleId });

    builder.HasOne<ApiKeyEntity>().WithMany()
      .HasForeignKey(x => x.ApiKeyId).HasPrincipalKey(x => x.ApiKeyId)
      .OnDelete(DeleteBehavior.Cascade);
    builder.HasOne<RoleEntity>().WithMany()
      .HasForeignKey(x => x.RoleId).HasPrincipalKey(x => x.RoleId)
      .OnDelete(DeleteBehavior.Cascade);
  }
}
