using Krakenar.Contracts.Contents;
using Krakenar.Web.Models.Search;
using Microsoft.AspNetCore.Mvc;

namespace Krakenar.Web.Models.PublishedContent;

public sealed record SearchPublishedContentsParameters : SearchParameters
{
  [FromQuery(Name = "type")]
  public Guid? ContentTypeId { get; set; }

  [FromQuery(Name = "language")]
  public Guid? LanguageId { get; set; }

  public SearchPublishedContentsPayload ToPayload()
  {
    SearchPublishedContentsPayload payload = new()
    {
      ContentTypeId = ContentTypeId,
      LanguageId = LanguageId
    };
    Fill(payload);
    return payload;
  }
}
