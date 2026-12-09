using Krakenar.Contracts;
using Krakenar.Contracts.Configuration;
using Krakenar.Core.Configuration.Commands;
using Krakenar.Core.Configuration.Queries;
using Logitar.CQRS;
using Microsoft.Extensions.DependencyInjection;

namespace Krakenar.Core.Configuration;

public class ConfigurationService : IConfigurationService
{
  public static void Register(IServiceCollection services)
  {
    services.AddTransient<IConfigurationService, ConfigurationService>();
    services.AddTransient<ICommandHandler<ReplaceConfigurationCommand, ConfigurationDto>, ReplaceConfigurationCommandHandler>();
    services.AddTransient<ICommandHandler<RotateConfigurationSigningKeyCommand, ConfigurationDto>, RotateConfigurationSigningKeyCommandHandler>();
    services.AddTransient<ICommandHandler<UpdateConfigurationCommand, ConfigurationDto>, UpdateConfigurationCommandHandler>();
    services.AddTransient<IQueryHandler<ReadConfigurationQuery, ConfigurationDto>, ReadConfigurationQueryHandler>();
  }

  protected virtual ICommandBus CommandBus { get; }
  protected virtual IQueryBus QueryBus { get; }

  public ConfigurationService(ICommandBus commandBus, IQueryBus queryBus)
  {
    CommandBus = commandBus;
    QueryBus = queryBus;
  }

  public virtual async Task<ConfigurationDto> ReadAsync(IRequestOptions? options)
  {
    ReadConfigurationQuery query = new();
    return await QueryBus.ExecuteAsync(query, options?.CancellationToken ?? default);
  }

  public virtual async Task<ConfigurationDto> ReplaceAsync(ReplaceConfigurationPayload payload, IRequestOptions? options)
  {
    ReplaceConfigurationCommand command = new(payload);
    return await CommandBus.ExecuteAsync(command, options?.CancellationToken ?? default);
  }

  public virtual async Task<ConfigurationDto> RotateSigningKeyAsync(IRequestOptions? options)
  {
    RotateConfigurationSigningKeyCommand command = new();
    return await CommandBus.ExecuteAsync(command, options?.CancellationToken ?? default);
  }

  public virtual async Task<ConfigurationDto> UpdateAsync(UpdateConfigurationPayload payload, IRequestOptions? options)
  {
    UpdateConfigurationCommand command = new(payload);
    return await CommandBus.ExecuteAsync(command, options?.CancellationToken ?? default);
  }
}
