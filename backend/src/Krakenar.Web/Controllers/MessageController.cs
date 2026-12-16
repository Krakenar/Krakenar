using Krakenar.Contracts;
using Krakenar.Contracts.Messages;
using Krakenar.Contracts.Search;
using Krakenar.Web.Models.Message;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Krakenar.Web.Controllers;

[ApiController]
[Authorize]
[Route("api/messages")]
public class MessageController : ControllerBase
{
  protected virtual IMessageService MessageService { get; }

  public MessageController(IMessageService messageService)
  {
    MessageService = messageService;
  }

  [HttpPost("{id}/cancel")]
  public virtual async Task<ActionResult<MessageDto>> CancelAsync(Guid id, CancellationToken cancellationToken)
  {
    MessageDto message = await MessageService.CancelAsync(id, new RequestOptions(cancellationToken));
    return Ok(message);
  }

  [HttpGet("{id}")]
  public virtual async Task<ActionResult<MessageDto>> ReadAsync(Guid id, CancellationToken cancellationToken)
  {
    MessageDto? message = await MessageService.ReadAsync(id, new RequestOptions(cancellationToken));
    return message is null ? NotFound() : Ok(message);
  }

  [HttpPost]
  public virtual async Task<ActionResult<SendMessageResult>> SendAsync([FromBody] SendMessagePayload payload, CancellationToken cancellationToken)
  {
    SendMessageResult sentMessages = await MessageService.SendAsync(payload, new RequestOptions(cancellationToken));
    if (sentMessages.Ids.Count == 1)
    {
      Uri location = new($"{Request.Scheme}://{Request.Host}/api/messages/{sentMessages.Ids.Single()}", UriKind.Absolute);
      return Created(location, sentMessages);
    }
    return Ok(sentMessages);
  }

  [HttpGet]
  public virtual async Task<ActionResult<SearchResults<MessageDto>>> SearchAsync([FromQuery] SearchMessagesParameters parameters, CancellationToken cancellationToken)
  {
    SearchMessagesPayload payload = parameters.ToPayload();
    SearchResults<MessageDto> messages = await MessageService.SearchAsync(payload, new RequestOptions(cancellationToken));
    return Ok(messages);
  }
}
