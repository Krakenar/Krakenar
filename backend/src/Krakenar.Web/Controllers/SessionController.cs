using Krakenar.Contracts;
using Krakenar.Contracts.Search;
using Krakenar.Contracts.Sessions;
using Krakenar.Web.Models.Session;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Krakenar.Web.Controllers;

[ApiController]
[Authorize]
[Route("api/sessions")]
public sealed class SessionController : ControllerBase
{
  private const string GetByIdRoute = "GetSession";

  private readonly ISessionService _sessionService;

  public SessionController(ISessionService sessionService)
  {
    _sessionService = sessionService;
  }

  [HttpPost]
  public async Task<ActionResult<SessionDto>> CreateAsync([FromBody] CreateSessionPayload payload, CancellationToken cancellationToken)
  {
    SessionDto session = await _sessionService.CreateAsync(payload, new RequestOptions(cancellationToken));
    return CreatedAtRoute(GetByIdRoute, new { id = session.Id }, session);
  }

  [HttpGet("{id}", Name = GetByIdRoute)]
  public async Task<ActionResult<SessionDto>> ReadAsync(Guid id, CancellationToken cancellationToken)
  {
    SessionDto? session = await _sessionService.ReadAsync(id, new RequestOptions(cancellationToken));
    return session is null ? NotFound() : Ok(session);
  }

  [HttpPost("renew")]
  public async Task<ActionResult<SessionDto>> RenewAsync([FromBody] RenewSessionPayload payload, CancellationToken cancellationToken)
  {
    SessionDto session = await _sessionService.RenewAsync(payload, new RequestOptions(cancellationToken));
    return Ok(session);
  }

  [HttpGet]
  public async Task<ActionResult<SearchResults<SessionDto>>> SearchAsync([FromQuery] SearchSessionsParameters parameters, CancellationToken cancellationToken)
  {
    SearchSessionsPayload payload = parameters.ToPayload();
    SearchResults<SessionDto> sessions = await _sessionService.SearchAsync(payload, new RequestOptions(cancellationToken));
    return Ok(sessions);
  }

  [HttpPost("sign/in")]
  [EnableRateLimiting(RateLimitingPolicies.Authentication)]
  public async Task<ActionResult<SessionDto>> SignInAsync([FromBody] SignInSessionPayload payload, CancellationToken cancellationToken)
  {
    SessionDto session = await _sessionService.SignInAsync(payload, new RequestOptions(cancellationToken));
    return CreatedAtRoute(GetByIdRoute, new { id = session.Id }, session);
  }

  [HttpPost("{id}/sign/out")]
  public async Task<ActionResult<SessionDto>> SignOutAsync(Guid id, CancellationToken cancellationToken)
  {
    SessionDto session = await _sessionService.SignOutAsync(id, new RequestOptions(cancellationToken));
    return Ok(session);
  }
}
