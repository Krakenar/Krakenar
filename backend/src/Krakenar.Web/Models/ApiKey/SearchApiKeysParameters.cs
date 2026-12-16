using Krakenar.Contracts.ApiKeys;
using Krakenar.Web.Models.Search;
using Microsoft.AspNetCore.Mvc;

namespace Krakenar.Web.Models.ApiKey;

public sealed record SearchApiKeysParameters : SearchParameters
{
  [FromQuery(Name = "authenticated")]
  public bool? HasAuthenticated { get; set; }

  [FromQuery(Name = "role")]
  public Guid? RoleId { get; set; }

  [FromQuery(Name = "expired")]
  public bool? IsExpired { get; set; }

  public SearchApiKeysPayload ToPayload()
  {
    SearchApiKeysPayload payload = new()
    {
      HasAuthenticated = HasAuthenticated,
      RoleId = RoleId,
      IsExpired = IsExpired
    };
    Fill(payload);
    return payload;
  }
}
