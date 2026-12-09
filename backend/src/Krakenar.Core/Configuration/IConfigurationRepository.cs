namespace Krakenar.Core.Configuration;

public interface IConfigurationRepository
{
  Task<ConfigurationAggregate?> LoadAsync(CancellationToken cancellationToken = default);

  Task SaveAsync(ConfigurationAggregate configuration, CancellationToken cancellationToken = default);
}
