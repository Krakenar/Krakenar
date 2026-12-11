using Krakenar.Contracts.Configuration;
using Logitar.CQRS;

namespace Krakenar.Core.Configuration.Queries;

public sealed record ReadConfigurationQuery : IQuery<ConfigurationDto>;

internal sealed class ReadConfigurationQueryHandler : IQueryHandler<ReadConfigurationQuery, ConfigurationDto>
{
  private readonly IConfigurationQuerier _configurationQuerier;

  public ReadConfigurationQueryHandler(IConfigurationQuerier configurationQuerier)
  {
    _configurationQuerier = configurationQuerier;
  }

  public async Task<ConfigurationDto> HandleAsync(ReadConfigurationQuery query, CancellationToken cancellationToken)
  {
    return await _configurationQuerier.ReadAsync(cancellationToken);
  }
}
