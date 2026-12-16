using Krakenar.Contracts.Senders;
using Krakenar.Web.Models.Search;
using Microsoft.AspNetCore.Mvc;

namespace Krakenar.Web.Models.Sender;

public sealed record SearchSendersParameters : SearchParameters
{
  [FromQuery(Name = "kind")]
  public SenderKind? Kind { get; set; }

  [FromQuery(Name = "provider")]
  public SenderProvider? Provider { get; set; }

  public SearchSendersPayload ToPayload()
  {
    SearchSendersPayload payload = new()
    {
      Kind = Kind,
      Provider = Provider
    };
    Fill(payload);
    return payload;
  }
}
