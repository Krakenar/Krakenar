using Krakenar.Contracts.Configuration;
using Krakenar.Core.Caching;
using Logitar.CQRS;

namespace Krakenar.Core.Configuration.Queries;

public sealed record ReadConfigurationQuery : IQuery<ConfigurationDto>;

internal sealed class ReadConfigurationQueryHandler : IQueryHandler<ReadConfigurationQuery, ConfigurationDto>
{
  private readonly ICacheService _cacheService;

  public ReadConfigurationQueryHandler(ICacheService cacheService)
  {
    _cacheService = cacheService;
  }

  public Task<ConfigurationDto> HandleAsync(ReadConfigurationQuery query, CancellationToken cancellationToken)
  {
    ConfigurationDto configuration = _cacheService.Configuration ?? throw new InvalidOperationException("The configuration was not found in the cache.");
    return Task.FromResult(configuration);
  }
}
