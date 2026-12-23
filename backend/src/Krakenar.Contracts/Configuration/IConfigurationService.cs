namespace Krakenar.Contracts.Configuration;

public interface IConfigurationService
{
  Task<ConfigurationDto> ReadAsync(IRequestOptions? options = null);
}
