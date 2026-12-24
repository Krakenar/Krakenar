using Krakenar.Contracts;
using Krakenar.Contracts.Configuration;
using Krakenar.Core.Configuration.Queries;
using Krakenar.Core.Cqrs;
using Microsoft.Extensions.DependencyInjection;

namespace Krakenar.Core.Configuration;

public class ConfigurationService : IConfigurationService
{
  public static void Register(IServiceCollection services)
  {
    services.AddTransient<IConfigurationService, ConfigurationService>();
    services.AddTransient<IQueryHandler<ReadConfigurationQuery, ConfigurationDto>, ReadConfigurationQueryHandler>();
  }

  protected virtual IQueryBus QueryBus { get; }

  public ConfigurationService(IQueryBus queryBus)
  {
    QueryBus = queryBus;
  }

  public virtual async Task<ConfigurationDto> ReadAsync(IRequestOptions? options)
  {
    ReadConfigurationQuery query = new();
    return await QueryBus.ExecuteAsync(query, options?.CancellationToken ?? default);
  }
}
