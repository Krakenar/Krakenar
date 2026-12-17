namespace Krakenar.EntityFrameworkCore.Entities;

internal sealed class UserRoleEntity
{
  public UserEntity? User { get; set; }
  public int UserId { get; set; }

  public RoleEntity? Role { get; set; }
  public int RoleId { get; set; }

  public UserRoleEntity(UserEntity user, RoleEntity role)
  {
    User = user;
    UserId = user.UserId;

    Role = role;
    RoleId = role.RoleId;
  }

  private UserRoleEntity()
  {
  }

  public override bool Equals(object? obj) => obj is UserRoleEntity entity && entity.UserId == UserId && entity.RoleId == RoleId;
  public override int GetHashCode() => HashCode.Combine(UserId, RoleId);
  public override string ToString() => $"{base.ToString()} (UserId={UserId}, RoleId={RoleId})";
}
