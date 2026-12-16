using Krakenar.Contracts;
using Krakenar.Contracts.Passwords;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Krakenar.Web.Controllers;

[ApiController]
[Authorize]
[Route("api/one-time-passwords")]
public sealed class OneTimePasswordController : ControllerBase
{
  private const string GetByIdRoute = "GetOneTimePassword";

  private readonly IOneTimePasswordService _oneTimePasswordService;

  public OneTimePasswordController(IOneTimePasswordService oneTimePasswordService)
  {
    _oneTimePasswordService = oneTimePasswordService;
  }

  [HttpPost]
  public async Task<ActionResult<OneTimePasswordDto>> CreateAsync([FromBody] CreateOneTimePasswordPayload payload, CancellationToken cancellationToken)
  {
    OneTimePasswordDto oneTimePassword = await _oneTimePasswordService.CreateAsync(payload, new RequestOptions(cancellationToken));
    return CreatedAtRoute(GetByIdRoute, new { id = oneTimePassword.Id }, oneTimePassword);
  }

  [HttpGet("{id}", Name = GetByIdRoute)]
  public async Task<ActionResult<OneTimePasswordDto>> ReadAsync(Guid id, CancellationToken cancellationToken)
  {
    OneTimePasswordDto? oneTimePassword = await _oneTimePasswordService.ReadAsync(id, new RequestOptions(cancellationToken));
    return oneTimePassword is null ? NotFound() : Ok(oneTimePassword);
  }

  [HttpPost("{id}/validate")]
  public async Task<ActionResult<OneTimePasswordDto>> ValidateAsync(Guid id, [FromBody] ValidateOneTimePasswordPayload payload, CancellationToken cancellationToken)
  {
    OneTimePasswordDto oneTimePassword = await _oneTimePasswordService.ValidateAsync(id, payload, new RequestOptions(cancellationToken));
    return Ok(oneTimePassword);
  }
}
