using Krakenar.Contracts.Contents;
using Krakenar.Web.Models.Search;
using Microsoft.AspNetCore.Mvc;

namespace Krakenar.Web.Models.Content;

public sealed record SearchContentLocalesParameters : SearchParameters
{
  [FromQuery(Name = "type")]
  public Guid? ContentTypeId { get; set; }

  [FromQuery(Name = "language")]
  public Guid? LanguageId { get; set; }

  public SearchContentLocalesPayload ToPayload()
  {
    SearchContentLocalesPayload payload = new()
    {
      ContentTypeId = ContentTypeId,
      LanguageId = LanguageId
    };
    Fill(payload);
    return payload;
  }
}
