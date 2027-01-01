using Krakenar.Contracts;
using Krakenar.Contracts.Sessions;
using Krakenar.Web.Extensions;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;
using Microsoft.Net.Http.Headers;

namespace Krakenar.Web.Authentication;

internal sealed class SessionAuthenticationOptions : AuthenticationSchemeOptions;

internal sealed class SessionAuthenticationHandler : AuthenticationHandler<SessionAuthenticationOptions>
{
  private readonly ISessionService _sessionService;

  public SessionAuthenticationHandler(ISessionService sessionService, IOptionsMonitor<SessionAuthenticationOptions> options, ILoggerFactory logger, UrlEncoder encoder)
    : base(options, logger, encoder)
  {
    _sessionService = sessionService;
  }

  protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
  {
    if (!Context.Request.Headers.ContainsKey(HeaderNames.Authorization))
    {
      Guid? sessionId = Context.GetSessionId();
      if (sessionId.HasValue)
      {
        SessionDto? session = await _sessionService.ReadAsync(sessionId.Value, new RequestOptions(Context.RequestAborted));
        if (session is null)
        {
          return Fail($"The session 'Id={sessionId}' was not found.");
        }
        else if (!session.IsActive)
        {
          return Fail($"The session 'Id={session.Id}' has ended.");
        }
        else if (session.User.IsDisabled)
        {
          return Fail($"The User is disabled for session 'Id={session.Id}'.");
        }
        else if (session.User.Realm is not null)
        {
          return Fail($"The user 'Id={session.User.Id}' belongs to a realm and cannot authenticate to the administration API.");
        }

        Context.SetSession(session);
        Context.SetUser(session.User);

        ClaimsPrincipal principal = new(session.CreateClaimsIdentity(Scheme.Name));
        AuthenticationTicket ticket = new(principal, Scheme.Name);

        return AuthenticateResult.Success(ticket);
      }
    }

    return AuthenticateResult.NoResult();
  }

  private AuthenticateResult Fail(string reason)
  {
    Context.SignOut();

    return AuthenticateResult.Fail(reason);
  }
}
