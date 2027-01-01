using Krakenar.Contracts;
using Krakenar.Contracts.ApiKeys;
using Krakenar.Core.ApiKeys;
using Krakenar.Web.Extensions;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;
using Microsoft.Net.Http.Headers;

namespace Krakenar.Web.Authentication;

internal sealed class ApiKeyAuthenticationOptions : AuthenticationSchemeOptions;

internal sealed class ApiKeyAuthenticationHandler : AuthenticationHandler<ApiKeyAuthenticationOptions>
{
  private readonly IApiKeyService _apiKeyService;

  public ApiKeyAuthenticationHandler(IApiKeyService apiKeyService, IOptionsMonitor<ApiKeyAuthenticationOptions> options, ILoggerFactory logger, UrlEncoder encoder)
    : base(options, logger, encoder)
  {
    _apiKeyService = apiKeyService;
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
        else if (XApiKey.HasPrefix(value.Parameter))
        {
          AuthenticateApiKeyPayload payload = new(value.Parameter);
          ApiKeyDto apiKey = await _apiKeyService.AuthenticateAsync(payload, new RequestOptions(Context.RequestAborted));
          if (apiKey.Realm is not null)
          {
            return AuthenticateResult.Fail($"The API key 'Id={apiKey.Id}' belongs to a realm and cannot authenticate to the administration API.");
          }

          Context.SetApiKey(apiKey);

          ClaimsPrincipal principal = new(apiKey.CreateClaimsIdentity(Scheme.Name));
          AuthenticationTicket ticket = new(principal, Scheme.Name);

          return AuthenticateResult.Success(ticket);
        }
      }
    }

    return AuthenticateResult.NoResult();
  }
}
