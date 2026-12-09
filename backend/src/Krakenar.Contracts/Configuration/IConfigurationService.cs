namespace Krakenar.Contracts.Configuration;

public interface IConfigurationService
{
  Task<ConfigurationDto> ReadAsync(IRequestOptions? options = null);
  Task<ConfigurationDto> ReplaceAsync(ReplaceConfigurationPayload payload, IRequestOptions? options = null);
  Task<ConfigurationDto> RotateSigningKeyAsync(IRequestOptions? options = null);
  Task<ConfigurationDto> UpdateAsync(UpdateConfigurationPayload payload, IRequestOptions? options = null);
}
