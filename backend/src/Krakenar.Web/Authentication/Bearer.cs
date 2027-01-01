using Krakenar.Contracts;
using Krakenar.Contracts.Sessions;
using Krakenar.Contracts.Users;
using Krakenar.Core.ApiKeys;
using Krakenar.Web.Extensions;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;
using Microsoft.Net.Http.Headers;

namespace Krakenar.Web.Authentication;

internal sealed class BearerAuthenticationOptions : AuthenticationSchemeOptions;

internal sealed class BearerAuthenticationHandler : AuthenticationHandler<BearerAuthenticationOptions>
{
  private readonly IOpenAuthenticationService _openAuthenticationService;

  public BearerAuthenticationHandler(IOpenAuthenticationService openAuthenticationService, IOptionsMonitor<BearerAuthenticationOptions> options, ILoggerFactory logger, UrlEncoder encoder)
    : base(options, logger, encoder)
  {
    _openAuthenticationService = openAuthenticationService;
  }

  protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
  {
    int count = Context.Request.Headers.Authorization.Count;
    if (count > 1)
    {
      return AuthenticateResult.Fail($"Multiple {HeaderNames.Authorization} header values ({count}) were received.");
    }
    else if (count == 1)
    {
      if (!AuthenticationHeaderValue.TryParse(Context.Request.Headers.Authorization.Single(), out AuthenticationHeaderValue? value))
      {
        return AuthenticateResult.Fail($"The {HeaderNames.Authorization} header value is not valid.");
      }
      else if (value.Scheme.Equals(Schemes.Bearer, StringComparison.OrdinalIgnoreCase))
      {
        if (string.IsNullOrWhiteSpace(value.Parameter))
        {
          return AuthenticateResult.Fail($"The {HeaderNames.Authorization} header parameter is missing.");
        }
        else if (!XApiKey.HasPrefix(value.Parameter))
        {
          UserDto user = await _openAuthenticationService.GetUserAsync(value.Parameter, Context.RequestAborted);
          if (user.IsDisabled)
          {
            return AuthenticateResult.Fail($"The user 'Id={user.Id}' is disabled.");
          }
          else if (user.Realm is not null)
          {
            return AuthenticateResult.Fail($"The user 'Id={user.Id}' belongs to a realm and cannot authenticate to the administration API.");
          }

          SessionDto? session = user.Sessions.Count == 1 ? user.Sessions.Single() : null;

          Context.SetUser(user);
          ClaimsPrincipal principal;
          if (session is null)
          {
            principal = new ClaimsPrincipal(user.CreateClaimsIdentity(Scheme.Name));
          }
          else
          {
            Context.SetSession(session);
            principal = new ClaimsPrincipal(session.CreateClaimsIdentity(Scheme.Name));
          }
          AuthenticationTicket ticket = new(principal, Scheme.Name);

          return AuthenticateResult.Success(ticket);
        }
      }
    }

    return AuthenticateResult.NoResult();
  }
}
