using Krakenar.Contracts.Templates;
using Krakenar.Web.Models.Search;
using Microsoft.AspNetCore.Mvc;

namespace Krakenar.Web.Models.Template;

public sealed record SearchTemplatesParameters : SearchParameters
{
  [FromQuery(Name = "type")]
  public string? ContentType { get; set; }

  public SearchTemplatesPayload ToPayload()
  {
    SearchTemplatesPayload payload = new()
    {
      ContentType = ContentType
    };
    Fill(payload);
    return payload;
  }
}
