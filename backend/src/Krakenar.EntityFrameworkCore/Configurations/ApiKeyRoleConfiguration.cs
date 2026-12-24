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

    builder.HasIndex(x => x.RoleId);

    builder.HasOne(x => x.ApiKey).WithMany(x => x.Roles)
      .HasForeignKey(x => x.ApiKeyId).HasPrincipalKey(x => x.ApiKeyId)
      .OnDelete(DeleteBehavior.Cascade);
    builder.HasOne(x => x.Role).WithMany()
      .HasForeignKey(x => x.RoleId).HasPrincipalKey(x => x.RoleId)
      .OnDelete(DeleteBehavior.Cascade);
  }
}
