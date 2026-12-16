using Krakenar.Contracts;
using Krakenar.Contracts.Search;
using Krakenar.Contracts.Senders;
using Krakenar.Web.Models.Sender;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Krakenar.Web.Controllers;

[ApiController]
[Authorize]
[Route("api/senders")]
public class SenderController : ControllerBase
{
  protected virtual ISenderService SenderService { get; }

  public SenderController(ISenderService senderService)
  {
    SenderService = senderService;
  }

  [HttpPost]
  public virtual async Task<ActionResult<SenderDto>> CreateAsync([FromBody] CreateOrReplaceSenderPayload payload, CancellationToken cancellationToken)
  {
    CreateOrReplaceSenderResult result = await SenderService.CreateOrReplaceAsync(payload, id: null, new RequestOptions(cancellationToken));
    return ToActionResult(result);
  }

  [HttpDelete("{id}")]
  public virtual async Task<ActionResult<SenderDto>> DeleteAsync(Guid id, CancellationToken cancellationToken)
  {
    SenderDto sender = await SenderService.DeleteAsync(id, new RequestOptions(cancellationToken));
    return Ok(sender);
  }

  [HttpGet("{id}")]
  public virtual async Task<ActionResult<SenderDto>> ReadAsync(Guid id, CancellationToken cancellationToken)
  {
    SenderDto? sender = await SenderService.ReadAsync(id, kind: null, new RequestOptions(cancellationToken));
    return sender is null ? NotFound() : Ok(sender);
  }

  [HttpGet("default/{kind}")]
  public virtual async Task<ActionResult<SenderDto>> ReadAsync(SenderKind kind, CancellationToken cancellationToken)
  {
    SenderDto? sender = await SenderService.ReadAsync(id: null, kind, new RequestOptions(cancellationToken));
    return sender is null ? NotFound() : Ok(sender);
  }

  [HttpPut("{id}")]
  public virtual async Task<ActionResult<SenderDto>> ReplaceAsync(Guid id, [FromBody] CreateOrReplaceSenderPayload payload, CancellationToken cancellationToken)
  {
    CreateOrReplaceSenderResult result = await SenderService.CreateOrReplaceAsync(payload, id, new RequestOptions(cancellationToken));
    return ToActionResult(result);
  }

  [HttpGet]
  public virtual async Task<ActionResult<SearchResults<SenderDto>>> SearchAsync([FromQuery] SearchSendersParameters parameters, CancellationToken cancellationToken)
  {
    SearchSendersPayload payload = parameters.ToPayload();
    SearchResults<SenderDto> senders = await SenderService.SearchAsync(payload, new RequestOptions(cancellationToken));
    return Ok(senders);
  }

  [HttpPut("{id}/default")]
  public virtual async Task<ActionResult<SenderDto>> SetDefaultAsync(Guid id, CancellationToken cancellationToken)
  {
    SenderDto sender = await SenderService.SetDefaultAsync(id, new RequestOptions(cancellationToken));
    return Ok(sender);
  }

  [HttpPatch("{id}")]
  public virtual async Task<ActionResult<SenderDto>> UpdateAsync(Guid id, [FromBody] UpdateSenderPayload payload, CancellationToken cancellationToken)
  {
    SenderDto sender = await SenderService.UpdateAsync(id, payload, new RequestOptions(cancellationToken));
    return Ok(sender);
  }

  protected virtual ActionResult<SenderDto> ToActionResult(CreateOrReplaceSenderResult result)
  {
    if (result.Created)
    {
      Uri location = new($"{Request.Scheme}://{Request.Host}/api/senders/{result.Sender.Id}", UriKind.Absolute);
      return Created(location, result.Sender);
    }

    return Ok(result.Sender);
  }
}
