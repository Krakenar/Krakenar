using Krakenar.Contracts;
using Krakenar.Contracts.Tokens;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Krakenar.Web.Controllers;

[ApiController]
[Authorize]
[Route("api/tokens")]
public class TokenController : ControllerBase
{
  protected virtual ITokenService TokenService { get; }

  public TokenController(ITokenService tokenService)
  {
    TokenService = tokenService;
  }

  [HttpPost]
  public virtual async Task<ActionResult<CreatedToken>> CreateAsync([FromBody] CreateTokenPayload payload, CancellationToken cancellationToken)
  {
    CreatedToken createdToken = await TokenService.CreateAsync(payload, new RequestOptions(cancellationToken));
    string? url = null;
    return Created(url, createdToken);
  }

  [HttpPost("validate")]
  public virtual async Task<ActionResult<ValidatedToken>> ValidateAsync([FromBody] ValidateTokenPayload payload, CancellationToken cancellationToken)
  {
    ValidatedToken validatedToken = await TokenService.ValidateAsync(payload, new RequestOptions(cancellationToken));
    return Ok(validatedToken);
  }
}
