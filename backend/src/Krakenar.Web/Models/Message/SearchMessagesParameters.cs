using Krakenar.Contracts.Messages;
using Krakenar.Web.Models.Search;
using Microsoft.AspNetCore.Mvc;

namespace Krakenar.Web.Models.Message;

public sealed record SearchMessagesParameters : SearchParameters
{
  [FromQuery(Name = "sender")]
  public Guid? SenderId { get; set; }

  [FromQuery(Name = "template")]
  public Guid? TemplateId { get; set; }

  [FromQuery(Name = "user")]
  public Guid? UserId { get; set; }

  [FromQuery(Name = "demo")]
  public bool? IsDemo { get; set; }

  [FromQuery(Name = "status")]
  public MessageStatus? Status { get; set; }

  public SearchMessagesPayload ToPayload()
  {
    SearchMessagesPayload payload = new()
    {
      SenderId = SenderId,
      TemplateId = TemplateId,
      UserId = UserId,
      IsDemo = IsDemo,
      Status = Status
    };
    Fill(payload);
    return payload;
  }
}
