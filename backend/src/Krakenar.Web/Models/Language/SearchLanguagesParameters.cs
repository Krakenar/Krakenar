using Krakenar.Contracts.Localization;
using Krakenar.Web.Models.Search;

namespace Krakenar.Web.Models.Language;

public sealed record SearchLanguagesParameters : SearchParameters
{
  public SearchLanguagesPayload ToPayload()
  {
    SearchLanguagesPayload payload = new();
    Fill(payload);
    return payload;
  }
}
