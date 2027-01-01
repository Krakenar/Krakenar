using FluentValidation;
using FluentValidation.Results;
using Krakenar.Contracts;
using Krakenar.Contracts.Realms;
using Krakenar.Contracts.Sessions;
using Krakenar.Core;
using Krakenar.Host.Models.Account;
using Krakenar.Web;
using Krakenar.Web.Authentication;
using Krakenar.Web.Extensions;
using Krakenar.Web.Models.Authentication;
using Krakenar.Web.Settings;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http.Extensions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Krakenar.Host.Controllers;

[AllowAnonymous]
[ApiController]
public class AccountController : ControllerBase
{
  private readonly AdminSettings _adminSettings;
  private readonly IApplicationContext _applicationContext;
  private readonly ILogger<AccountController> _logger;
  private readonly IOpenAuthenticationService _openAuthenticationService;
  private readonly ISessionService _sessionService;

  public AccountController(
    AdminSettings adminSettings,
    IApplicationContext applicationContext,
    ILogger<AccountController> logger,
    IOpenAuthenticationService openAuthenticationService,
    ISessionService sessionService)
  {
    _adminSettings = adminSettings;
    _applicationContext = applicationContext;
    _logger = logger;
    _openAuthenticationService = openAuthenticationService;
    _sessionService = sessionService;
  }

  [HttpPost("api/auth/token")]
  [EnableRateLimiting(RateLimitingPolicies.Authentication)]
  public async Task<ActionResult<TokenResponse>> GetTokenAsync([FromBody] GetTokenPayload input, CancellationToken cancellationToken)
  {
    new GetTokenPayload.Validator().ValidateAndThrow(input);
    EnsureGlobalScope();

    try
    {
      SessionDto session;
      if (!string.IsNullOrWhiteSpace(input.RefreshToken))
      {
        RenewSessionPayload payload = new(input.RefreshToken.Trim(), HttpContext.GetSessionCustomAttributes());
        session = await _sessionService.RenewAsync(payload, new RequestOptions(cancellationToken));
      }
      else if (input.Credentials is not null)
      {
        SignInSessionPayload payload = new(input.Credentials.Username, input.Credentials.Password, isPersistent: true, HttpContext.GetSessionCustomAttributes());
        session = await _sessionService.SignInAsync(payload, new RequestOptions(cancellationToken));
      }
      else
      {
        throw new ArgumentException($"Exactly one of the following properties must be specified: {nameof(input.RefreshToken)}, {nameof(input.Credentials)}.", nameof(input));
      }

      TokenResponse response = await _openAuthenticationService.GetTokenResponseAsync(session, cancellationToken);
      return Ok(response);
    }
    catch (UnauthorizedException exception) when (!_adminSettings.ExposeErrorDetail)
    {
      return InvalidCredentials(exception);
    }
  }

  [HttpPost("api/sign/in")]
  [EnableRateLimiting(RateLimitingPolicies.Authentication)]
  public async Task<ActionResult<CurrentUser>> SignInAsync([FromBody] SignInAccountPayload input, CancellationToken cancellationToken)
  {
    new SignInAccountPayload.Validator().ValidateAndThrow(input);
    EnsureGlobalScope();

    try
    {
      SignInSessionPayload payload = new(input.Username, input.Password, isPersistent: true, HttpContext.GetSessionCustomAttributes());
      SessionDto session = await _sessionService.SignInAsync(payload, new RequestOptions(cancellationToken));
      HttpContext.SignIn(session);

      CurrentUser currentUser = new(session);
      return Ok(currentUser);
    }
    catch (UnauthorizedException exception) when (!_adminSettings.ExposeErrorDetail)
    {
      return InvalidCredentials(exception);
    }
  }

  private void EnsureGlobalScope()
  {
    RealmDto? realm = _applicationContext.Realm;
    if (realm is not null)
    {
      ValidationFailure failure = new()
      {
        AttemptedValue = $"{realm.DisplayName ?? realm.UniqueSlug} (Id={realm.Id})",
        ErrorCode = "InvalidRealmHeader",
        ErrorMessage = "Sign-in and token issuance require the global scope.",
        PropertyName = Headers.Realm
      };
      throw new ValidationException([failure]);
    }
  }

  private ObjectResult InvalidCredentials(UnauthorizedException exception)
  {
    _logger.LogWarning(exception, "Invalid credentials: the specified credentials are not valid.");

    ErrorDto error = new("InvalidCredentials", "The specified credentials are not valid.");
    return Problem(
      detail: error.Message,
      instance: Request.GetDisplayUrl(),
      statusCode: StatusCodes.Status401Unauthorized,
      title: "Invalid Credentials",
      type: null,
      extensions: new Dictionary<string, object?> { ["error"] = error });
  }
}
