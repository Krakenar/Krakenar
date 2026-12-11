using Krakenar.Contracts.Configuration;

namespace Krakenar.Core.Configuration;

public interface IConfigurationQuerier
{
  Task<ConfigurationDto> ReadAsync(CancellationToken cancellationToken = default);
  Task<ConfigurationDto> ReadAsync(ConfigurationAggregate configuration, CancellationToken cancellationToken = default);
}
