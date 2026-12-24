using Krakenar.Contracts.ApiKeys;
using Krakenar.Core.Cqrs;
using Krakenar.Core.Permissions;

namespace Krakenar.Core.ApiKeys.Commands;

public sealed record DeleteApiKeyCommand(Guid Id) : ICommand<ApiKeyDto>;

internal sealed class DeleteApiKeyCommandHandler : ICommandHandler<DeleteApiKeyCommand, ApiKeyDto>
{
  private readonly IApiKeyQuerier _apiKeyQuerier;
  private readonly IApiKeyRepository _apiKeyRepository;
  private readonly IApplicationContext _applicationContext;
  private readonly IPermissionService _permissionService;

  public DeleteApiKeyCommandHandler(
    IApiKeyQuerier apiKeyQuerier,
    IApiKeyRepository apiKeyRepository,
    IApplicationContext applicationContext,
    IPermissionService permissionService)
  {
    _apiKeyQuerier = apiKeyQuerier;
    _apiKeyRepository = apiKeyRepository;
    _applicationContext = applicationContext;
    _permissionService = permissionService;
  }

  public async Task<ApiKeyDto> HandleAsync(DeleteApiKeyCommand command, CancellationToken cancellationToken)
  {
    ApiKeyId apiKeyId = new(_applicationContext.RealmId, command.Id);
    ApiKey apiKey = await _apiKeyRepository.LoadAsync(apiKeyId, cancellationToken)
      ?? throw new EntityNotFoundException(apiKeyId, nameof(command.Id));
    await _permissionService.CheckAsync(Actions.Delete, apiKey, cancellationToken);

    ApiKeyDto dto = await _apiKeyQuerier.ReadAsync(apiKey, cancellationToken);

    apiKey.Delete(_applicationContext.Timestamp, _applicationContext.Party);
    await _apiKeyRepository.SaveAsync(apiKey, cancellationToken);

    return dto;
  }
}
