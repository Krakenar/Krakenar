using FluentValidation;
using Krakenar.Contracts.Configuration;
using Krakenar.Core.Configuration.Validators;
using Krakenar.Core.Permissions;
using Krakenar.Core.Settings;
using Logitar.CQRS;

namespace Krakenar.Core.Configuration.Commands;

public sealed record UpdateConfigurationCommand(UpdateConfigurationPayload Payload) : ICommand<ConfigurationDto>;

internal sealed class UpdateConfigurationCommandHandler : ICommandHandler<UpdateConfigurationCommand, ConfigurationDto>
{
  private readonly IApplicationContext _applicationContext;
  private readonly IConfigurationQuerier _configurationQuerier;
  private readonly IConfigurationRepository _configurationRepository;
  private readonly IPermissionService _permissionService;

  public UpdateConfigurationCommandHandler(
    IApplicationContext applicationContext,
    IConfigurationQuerier configurationQuerier,
    IConfigurationRepository configurationRepository,
    IPermissionService permissionService)
  {
    _applicationContext = applicationContext;
    _configurationQuerier = configurationQuerier;
    _configurationRepository = configurationRepository;
    _permissionService = permissionService;
  }

  public async Task<ConfigurationDto> HandleAsync(UpdateConfigurationCommand command, CancellationToken cancellationToken)
  {
    UpdateConfigurationPayload payload = command.Payload;
    new UpdateConfigurationValidator().ValidateAndThrow(payload);

    ConfigurationAggregate configuration = await _configurationRepository.LoadAsync(cancellationToken)
       ?? throw new InvalidOperationException("The configuration was not loaded");
    await _permissionService.CheckAsync(Actions.Update, configuration, cancellationToken);

    configuration.Update(
      payload.UniqueNameSettings is null ? null : new UniqueNameSettings(payload.UniqueNameSettings),
      payload.PasswordSettings is null ? null : new PasswordSettings(payload.PasswordSettings),
      _applicationContext.Timestamp,
      _applicationContext.ActingParty);

    await _configurationRepository.SaveAsync(configuration, cancellationToken);

    return await _configurationQuerier.ReadAsync(configuration, cancellationToken);
  }
}
