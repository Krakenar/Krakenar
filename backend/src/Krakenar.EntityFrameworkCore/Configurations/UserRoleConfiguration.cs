using Krakenar.EntityFrameworkCore.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Krakenar.EntityFrameworkCore.Configurations;

internal sealed class UserRoleConfiguration : IEntityTypeConfiguration<UserRoleEntity>
{
  public void Configure(EntityTypeBuilder<UserRoleEntity> builder)
  {
    builder.ToTable(nameof(KrakenarContext.UserRoles), Schemas.Identity);
    builder.HasKey(x => new { x.UserId, x.RoleId });

    builder.HasIndex(x => x.RoleId);

    builder.HasOne(x => x.User).WithMany(x => x.Roles)
      .HasForeignKey(x => x.UserId).HasPrincipalKey(x => x.UserId)
      .OnDelete(DeleteBehavior.Cascade);
    builder.HasOne(x => x.Role).WithMany()
      .HasForeignKey(x => x.RoleId).HasPrincipalKey(x => x.RoleId)
      .OnDelete(DeleteBehavior.Cascade);
  }
}
