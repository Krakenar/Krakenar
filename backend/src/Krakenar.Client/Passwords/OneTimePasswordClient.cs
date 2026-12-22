using Krakenar.Contracts;
using Krakenar.Contracts.Passwords;

namespace Krakenar.Client.Passwords;

internal sealed class OneTimePasswordClient : KrakenarClient, IOneTimePasswordService
{
  private const string BasePath = "/api/one-time-passwords";

  public OneTimePasswordClient(HttpClient httpClient, KrakenarSettings settings) : base(httpClient, settings)
  {
  }

  public async Task<OneTimePasswordDto> CreateAsync(CreateOneTimePasswordPayload payload, IRequestOptions? options)
  {
    return (await PostAsync<OneTimePasswordDto>(GetPath(), payload, options)).GetValue();
  }

  public async Task<OneTimePasswordDto?> ReadAsync(Guid id, IRequestOptions? options)
  {
    return (await GetAsync<OneTimePasswordDto>(GetPath(id), options)).Value;
  }

  public async Task<OneTimePasswordDto> ValidateAsync(Guid id, ValidateOneTimePasswordPayload payload, IRequestOptions? options)
  {
    return (await PostAsync<OneTimePasswordDto>(new Uri($"{GetPath(id)}/validate", UriKind.Relative), payload, options)).GetValue();
  }

  private static Uri GetPath(Guid? id = null) => new(id.HasValue ? $"{BasePath}/{id}" : BasePath, UriKind.Relative);
}
