using Krakenar.Contracts;
using Krakenar.Contracts.Users;
using Krakenar.Web.Extensions;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;
using Microsoft.Net.Http.Headers;

namespace Krakenar.Web.Authentication;

internal sealed class BasicAuthenticationOptions : AuthenticationSchemeOptions;

internal sealed class BasicAuthenticationHandler : AuthenticationHandler<BasicAuthenticationOptions>
{
  private static readonly Encoding _encoding = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);

  private readonly IUserService _userService;

  public BasicAuthenticationHandler(IUserService userService, IOptionsMonitor<BasicAuthenticationOptions> options, ILoggerFactory logger, UrlEncoder encoder)
    : base(options, logger, encoder)
  {
    _userService = userService;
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
      else if (value.Scheme.Equals(Schemes.Basic, StringComparison.OrdinalIgnoreCase))
      {
        if (string.IsNullOrWhiteSpace(value.Parameter))
        {
          return AuthenticateResult.Fail($"The {HeaderNames.Authorization} header parameter is missing.");
        }

        string username;
        string password;
        try
        {
          byte[] bytes = Convert.FromBase64String(value.Parameter);
          string credentials = _encoding.GetString(bytes);
          int index = credentials.IndexOf(':');
          if (index <= 0)
          {
            return AuthenticateResult.Fail($"The {Schemes.Basic} credentials are not valid.");
          }

          username = credentials[..index];
          password = credentials[(index + 1)..];
        }
        catch (Exception exception) when (exception is FormatException or DecoderFallbackException)
        {
          return AuthenticateResult.Fail($"The {Schemes.Basic} credentials are not valid.");
        }

        AuthenticateUserPayload payload = new(username, password);
        UserDto user = await _userService.AuthenticateAsync(payload, new RequestOptions(Context.RequestAborted));
        if (user.Realm is not null)
        {
          return AuthenticateResult.Fail($"The user 'Id={user.Id}' belongs to a realm and cannot authenticate to the administration API.");
        }

        Context.SetUser(user);

        ClaimsPrincipal principal = new(user.CreateClaimsIdentity(Scheme.Name));
        AuthenticationTicket ticket = new(principal, Scheme.Name);

        return AuthenticateResult.Success(ticket);
      }
    }

    return AuthenticateResult.NoResult();
  }
}
