using Krakenar.Contracts;
using Krakenar.Contracts.Configuration;

namespace Krakenar.Client.Configuration;

internal sealed class ConfigurationClient : KrakenarClient, IConfigurationService
{
  public ConfigurationClient(HttpClient httpClient, KrakenarSettings settings) : base(httpClient, settings)
  {
  }

  public async Task<ConfigurationDto> ReadAsync(IRequestOptions? options)
  {
    return (await GetAsync<ConfigurationDto>(new Uri("/api/configuration", UriKind.Relative), options)).GetValue();
  }
}
