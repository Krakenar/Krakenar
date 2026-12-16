using Krakenar.Contracts.Realms;
using Krakenar.Web.Models.Search;

namespace Krakenar.Web.Models.Realm;

public record SearchRealmsParameters : SearchParameters
{
  public SearchRealmsPayload ToPayload()
  {
    SearchRealmsPayload payload = new();
    Fill(payload);
    return payload;
  }
}
