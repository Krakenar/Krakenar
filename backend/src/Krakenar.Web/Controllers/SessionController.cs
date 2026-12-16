using Krakenar.Contracts;
using Krakenar.Contracts.Search;
using Krakenar.Contracts.Sessions;
using Krakenar.Web.Models.Session;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Krakenar.Web.Controllers;

[ApiController]
[Authorize]
[Route("api/sessions")]
public class SessionController : ControllerBase
{
  protected virtual ISessionService SessionService { get; }

  public SessionController(ISessionService sessionService)
  {
    SessionService = sessionService;
  }

  [HttpPost]
  public virtual async Task<ActionResult<SessionDto>> CreateAsync([FromBody] CreateSessionPayload payload, CancellationToken cancellationToken)
  {
    SessionDto session = await SessionService.CreateAsync(payload, new RequestOptions(cancellationToken));
    return Created(session);
  }

  [HttpGet("{id}")]
  public virtual async Task<ActionResult<SessionDto>> ReadAsync(Guid id, CancellationToken cancellationToken)
  {
    SessionDto? session = await SessionService.ReadAsync(id, new RequestOptions(cancellationToken));
    return session is null ? NotFound() : Ok(session);
  }

  [HttpPost("renew")]
  public virtual async Task<ActionResult<SessionDto>> RenewAsync([FromBody] RenewSessionPayload payload, CancellationToken cancellationToken)
  {
    SessionDto session = await SessionService.RenewAsync(payload, new RequestOptions(cancellationToken));
    return Ok(session);
  }

  [HttpGet]
  public virtual async Task<ActionResult<SearchResults<SessionDto>>> SearchAsync([FromQuery] SearchSessionsParameters parameters, CancellationToken cancellationToken)
  {
    SearchSessionsPayload payload = parameters.ToPayload();
    SearchResults<SessionDto> sessions = await SessionService.SearchAsync(payload, new RequestOptions(cancellationToken));
    return Ok(sessions);
  }

  [HttpPost("sign/in")]
  public virtual async Task<ActionResult<SessionDto>> SignInAsync([FromBody] SignInSessionPayload payload, CancellationToken cancellationToken)
  {
    SessionDto session = await SessionService.SignInAsync(payload, new RequestOptions(cancellationToken));
    return Created(session);
  }

  [HttpPost("{id}/sign/out")]
  public virtual async Task<ActionResult<SessionDto>> SignOutAsync(Guid id, CancellationToken cancellationToken)
  {
    SessionDto session = await SessionService.SignOutAsync(id, new RequestOptions(cancellationToken));
    return Ok(session);
  }

  protected virtual ActionResult<SessionDto> Created(SessionDto session)
  {
    Uri location = new($"{Request.Scheme}://{Request.Host}/api/sessions/{session.Id}", UriKind.Absolute);
    return Created(location, session);
  }
}
