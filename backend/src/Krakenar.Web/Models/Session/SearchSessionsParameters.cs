using Krakenar.Contracts.Sessions;
using Krakenar.Web.Models.Search;
using Microsoft.AspNetCore.Mvc;

namespace Krakenar.Web.Models.Session;

public sealed record SearchSessionsParameters : SearchParameters
{
  [FromQuery(Name = "user")]
  public Guid? UserId { get; set; }

  [FromQuery(Name = "active")]
  public bool? IsActive { get; set; }

  [FromQuery(Name = "persistent")]
  public bool? IsPersistent { get; set; }

  public SearchSessionsPayload ToPayload()
  {
    SearchSessionsPayload payload = new()
    {
      UserId = UserId,
      IsActive = IsActive,
      IsPersistent = IsPersistent
    };
    Fill(payload);
    return payload;
  }
}
