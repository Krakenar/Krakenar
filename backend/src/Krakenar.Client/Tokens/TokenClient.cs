using Krakenar.Contracts;
using Krakenar.Contracts.Tokens;

namespace Krakenar.Client.Tokens;

internal sealed class TokenClient : KrakenarClient, ITokenService
{
  private const string BasePath = "/api/tokens";

  public TokenClient(HttpClient httpClient, KrakenarSettings settings) : base(httpClient, settings)
  {
  }

  public async Task<CreatedToken> CreateAsync(CreateTokenPayload payload, IRequestOptions? options)
  {
    return (await PostAsync<CreatedToken>(new Uri(BasePath, UriKind.Relative), payload, options)).GetValue();
  }

  public async Task<ValidatedToken> ValidateAsync(ValidateTokenPayload payload, IRequestOptions? options)
  {
    return (await PostAsync<ValidatedToken>(new Uri($"{BasePath}/validate", UriKind.Relative), payload, options)).GetValue();
  }
}
