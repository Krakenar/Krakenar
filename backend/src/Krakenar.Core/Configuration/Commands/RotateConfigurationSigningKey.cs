using Krakenar.Contracts.Configuration;
using Krakenar.Core.Permissions;
using Krakenar.Core.Tokens;
using Logitar.CQRS;

namespace Krakenar.Core.Configuration.Commands;

public sealed record RotateConfigurationSigningKeyCommand : ICommand<ConfigurationDto>;

internal sealed class RotateConfigurationSigningKeyCommandHandler : ICommandHandler<RotateConfigurationSigningKeyCommand, ConfigurationDto>
{
  private readonly IApplicationContext _applicationContext;
  private readonly IConfigurationQuerier _configurationQuerier;
  private readonly IConfigurationRepository _configurationRepository;
  private readonly IPermissionService _permissionService;
  private readonly ITokenManager _tokenManager;

  public RotateConfigurationSigningKeyCommandHandler(
    IApplicationContext applicationContext,
    IConfigurationQuerier configurationQuerier,
    IConfigurationRepository configurationRepository,
    IPermissionService permissionService,
    ITokenManager tokenManager)
  {
    _applicationContext = applicationContext;
    _configurationQuerier = configurationQuerier;
    _configurationRepository = configurationRepository;
    _permissionService = permissionService;
    _tokenManager = tokenManager;
  }

  public async Task<ConfigurationDto> HandleAsync(RotateConfigurationSigningKeyCommand command, CancellationToken cancellationToken)
  {
    ConfigurationAggregate configuration = await _configurationRepository.LoadAsync(cancellationToken)
      ?? throw new InvalidOperationException("The configuration was not loaded");
    await _permissionService.CheckAsync(Actions.RotateSigningKey, configuration, cancellationToken);

    SigningKey signingKey = _tokenManager.GenerateSigningKey();
    configuration.RotateSigningKey(signingKey, _applicationContext.Timestamp, _applicationContext.Party);

    await _configurationRepository.SaveAsync(configuration, cancellationToken);

    return await _configurationQuerier.ReadAsync(configuration, cancellationToken);
  }
}
