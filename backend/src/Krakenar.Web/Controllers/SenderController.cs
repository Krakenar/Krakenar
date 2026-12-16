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
public sealed class SenderController : ControllerBase
{
  private readonly ISenderService _senderService;

  public SenderController(ISenderService senderService)
  {
    _senderService = senderService;
  }

  [HttpPost]
  public async Task<ActionResult<SenderDto>> CreateAsync([FromBody] CreateOrReplaceSenderPayload payload, CancellationToken cancellationToken)
  {
    CreateOrReplaceSenderResult result = await _senderService.CreateOrReplaceAsync(payload, id: null, new RequestOptions(cancellationToken));
    return ToActionResult(result);
  }

  [HttpDelete("{id}")]
  public async Task<ActionResult<SenderDto>> DeleteAsync(Guid id, CancellationToken cancellationToken)
  {
    SenderDto sender = await _senderService.DeleteAsync(id, new RequestOptions(cancellationToken));
    return Ok(sender);
  }

  [HttpGet("{id}")]
  public async Task<ActionResult<SenderDto>> ReadAsync(Guid id, CancellationToken cancellationToken)
  {
    SenderDto? sender = await _senderService.ReadAsync(id, kind: null, new RequestOptions(cancellationToken));
    return sender is null ? NotFound() : Ok(sender);
  }

  [HttpGet("default/{kind}")]
  public async Task<ActionResult<SenderDto>> ReadAsync(SenderKind kind, CancellationToken cancellationToken)
  {
    SenderDto? sender = await _senderService.ReadAsync(id: null, kind, new RequestOptions(cancellationToken));
    return sender is null ? NotFound() : Ok(sender);
  }

  [HttpPut("{id}")]
  public async Task<ActionResult<SenderDto>> ReplaceAsync(Guid id, [FromBody] CreateOrReplaceSenderPayload payload, CancellationToken cancellationToken)
  {
    CreateOrReplaceSenderResult result = await _senderService.CreateOrReplaceAsync(payload, id, new RequestOptions(cancellationToken));
    return ToActionResult(result);
  }

  [HttpGet]
  public async Task<ActionResult<SearchResults<SenderDto>>> SearchAsync([FromQuery] SearchSendersParameters parameters, CancellationToken cancellationToken)
  {
    SearchSendersPayload payload = parameters.ToPayload();
    SearchResults<SenderDto> senders = await _senderService.SearchAsync(payload, new RequestOptions(cancellationToken));
    return Ok(senders);
  }

  [HttpPut("{id}/default")]
  public async Task<ActionResult<SenderDto>> SetDefaultAsync(Guid id, CancellationToken cancellationToken)
  {
    SenderDto sender = await _senderService.SetDefaultAsync(id, new RequestOptions(cancellationToken));
    return Ok(sender);
  }

  [HttpPatch("{id}")]
  public async Task<ActionResult<SenderDto>> UpdateAsync(Guid id, [FromBody] UpdateSenderPayload payload, CancellationToken cancellationToken)
  {
    SenderDto sender = await _senderService.UpdateAsync(id, payload, new RequestOptions(cancellationToken));
    return Ok(sender);
  }

  private ActionResult<SenderDto> ToActionResult(CreateOrReplaceSenderResult result)
  {
    if (result.Created)
    {
      Uri location = new($"{Request.Scheme}://{Request.Host}/api/senders/{result.Sender.Id}", UriKind.Absolute);
      return Created(location, result.Sender);
    }

    return Ok(result.Sender);
  }
}
