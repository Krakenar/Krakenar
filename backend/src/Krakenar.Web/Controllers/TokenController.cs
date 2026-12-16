using Krakenar.Contracts;
using Krakenar.Contracts.Tokens;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Krakenar.Web.Controllers;

[ApiController]
[Authorize]
[Route("api/tokens")]
public sealed class TokenController : ControllerBase
{
  private readonly ITokenService _tokenService;

  public TokenController(ITokenService tokenService)
  {
    _tokenService = tokenService;
  }

  [HttpPost]
  public async Task<ActionResult<CreatedToken>> CreateAsync([FromBody] CreateTokenPayload payload, CancellationToken cancellationToken)
  {
    CreatedToken createdToken = await _tokenService.CreateAsync(payload, new RequestOptions(cancellationToken));
    string? url = null;
    return Created(url, createdToken);
  }

  [HttpPost("validate")]
  public async Task<ActionResult<ValidatedToken>> ValidateAsync([FromBody] ValidateTokenPayload payload, CancellationToken cancellationToken)
  {
    ValidatedToken validatedToken = await _tokenService.ValidateAsync(payload, new RequestOptions(cancellationToken));
    return Ok(validatedToken);
  }
}
