namespace Krakenar.EntityFrameworkCore.Entities;

internal sealed class ApiKeyRoleEntity
{
  public ApiKeyEntity? ApiKey { get; set; }
  public int ApiKeyId { get; set; }

  public RoleEntity? Role { get; set; }
  public int RoleId { get; set; }

  public ApiKeyRoleEntity(ApiKeyEntity apiKey, RoleEntity role)
  {
    ApiKey = apiKey;
    ApiKeyId = apiKey.ApiKeyId;

    Role = role;
    RoleId = role.RoleId;
  }

  private ApiKeyRoleEntity()
  {
  }

  public override bool Equals(object? obj) => obj is ApiKeyRoleEntity entity && entity.ApiKeyId == ApiKeyId && entity.RoleId == RoleId;
  public override int GetHashCode() => HashCode.Combine(ApiKeyId, RoleId);
  public override string ToString() => $"{base.ToString()} (ApiKeyId={ApiKeyId}, RoleId={RoleId})";
}
