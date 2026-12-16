using Krakenar.Contracts;
using Krakenar.Contracts.Passwords;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Krakenar.Web.Controllers;

[ApiController]
[Authorize]
[Route("api/one-time-passwords")]
public class OneTimePasswordController : ControllerBase
{
  protected virtual IOneTimePasswordService OneTimePasswordService { get; }

  public OneTimePasswordController(IOneTimePasswordService oneTimePasswordService)
  {
    OneTimePasswordService = oneTimePasswordService;
  }

  [HttpPost]
  public virtual async Task<ActionResult<OneTimePasswordDto>> CreateAsync([FromBody] CreateOneTimePasswordPayload payload, CancellationToken cancellationToken)
  {
    OneTimePasswordDto oneTimePassword = await OneTimePasswordService.CreateAsync(payload, new RequestOptions(cancellationToken));
    Uri location = new($"{Request.Scheme}://{Request.Host}/api/one-time-passwords/{oneTimePassword.Id}", UriKind.Absolute);
    return Created(location, oneTimePassword);
  }

  [HttpGet("{id}")]
  public virtual async Task<ActionResult<OneTimePasswordDto>> ReadAsync(Guid id, CancellationToken cancellationToken)
  {
    OneTimePasswordDto? oneTimePassword = await OneTimePasswordService.ReadAsync(id, new RequestOptions(cancellationToken));
    return oneTimePassword is null ? NotFound() : Ok(oneTimePassword);
  }

  [HttpPost("{id}/validate")]
  public virtual async Task<ActionResult<OneTimePasswordDto>> ValidateAsync(Guid id, [FromBody] ValidateOneTimePasswordPayload payload, CancellationToken cancellationToken)
  {
    OneTimePasswordDto oneTimePassword = await OneTimePasswordService.ValidateAsync(id, payload, new RequestOptions(cancellationToken));
    return Ok(oneTimePassword);
  }
}
