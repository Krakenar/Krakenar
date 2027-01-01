using Krakenar.Contracts;
using Krakenar.Contracts.Messages;
using Krakenar.Contracts.Search;
using Krakenar.Web.Models.Message;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Krakenar.Web.Controllers;

[ApiController]
[Authorize]
[Route("api/messages")]
public sealed class MessageController : ControllerBase
{
  private const string GetByIdRoute = "GetMessage";

  private readonly IMessageService _messageService;

  public MessageController(IMessageService messageService)
  {
    _messageService = messageService;
  }

  [HttpPost("{id}/cancel")]
  public async Task<ActionResult<MessageDto>> CancelAsync(Guid id, CancellationToken cancellationToken)
  {
    MessageDto message = await _messageService.CancelAsync(id, new RequestOptions(cancellationToken));
    return Ok(message);
  }

  [HttpGet("{id}", Name = GetByIdRoute)]
  public async Task<ActionResult<MessageDto>> ReadAsync(Guid id, CancellationToken cancellationToken)
  {
    MessageDto? message = await _messageService.ReadAsync(id, new RequestOptions(cancellationToken));
    return message is null ? NotFound() : Ok(message);
  }

  [HttpPost]
  [EnableRateLimiting(RateLimitingPolicies.Messaging)]
  public async Task<ActionResult<SendMessageResult>> SendAsync([FromBody] SendMessagePayload payload, CancellationToken cancellationToken)
  {
    SendMessageResult sentMessages = await _messageService.SendAsync(payload, new RequestOptions(cancellationToken));
    if (sentMessages.Ids.Count == 1)
    {
      return CreatedAtRoute(GetByIdRoute, new { id = sentMessages.Ids.Single() }, sentMessages);
    }
    return Ok(sentMessages);
  }

  [HttpGet]
  public async Task<ActionResult<SearchResults<MessageDto>>> SearchAsync([FromQuery] SearchMessagesParameters parameters, CancellationToken cancellationToken)
  {
    SearchMessagesPayload payload = parameters.ToPayload();
    SearchResults<MessageDto> messages = await _messageService.SearchAsync(payload, new RequestOptions(cancellationToken));
    return Ok(messages);
  }
}
