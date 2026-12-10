using Krakenar.Contracts.Search;

namespace Krakenar.Contracts.ApiKeys;

public record SearchApiKeysPayload : SearchPayload<ApiKeySort>
{
  public bool? HasAuthenticated { get; set; }
  public Guid? RoleId { get; set; }
  public bool? IsExpired { get; set; }
}
