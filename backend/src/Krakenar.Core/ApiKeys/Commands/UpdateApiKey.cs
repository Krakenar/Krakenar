using FluentValidation;
using Krakenar.Contracts;
using Krakenar.Contracts.ApiKeys;
using Krakenar.Core.ApiKeys.Validators;
using Krakenar.Core.Cqrs;
using Krakenar.Core.Permissions;

namespace Krakenar.Core.ApiKeys.Commands;

public sealed record UpdateApiKeyCommand(Guid Id, UpdateApiKeyPayload Payload) : ICommand<ApiKeyDto>;

internal sealed class UpdateApiKeyCommandHandler : ICommandHandler<UpdateApiKeyCommand, ApiKeyDto>
{
  private readonly IApiKeyQuerier _apiKeyQuerier;
  private readonly IApiKeyRepository _apiKeyRepository;
  private readonly IApplicationContext _applicationContext;
  private readonly IPermissionService _permissionService;

  public UpdateApiKeyCommandHandler(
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

  public async Task<ApiKeyDto> HandleAsync(UpdateApiKeyCommand command, CancellationToken cancellationToken)
  {
    UpdateApiKeyPayload payload = command.Payload;
    new UpdateApiKeyValidator().ValidateAndThrow(payload);

    ApiKeyId apiKeyId = new(_applicationContext.RealmId, command.Id);
    ApiKey apiKey = await _apiKeyRepository.LoadAsync(apiKeyId, cancellationToken)
      ?? throw new EntityNotFoundException(apiKeyId, nameof(command.Id));
    await _permissionService.CheckAsync(Actions.Update, apiKey, cancellationToken);

    apiKey.Update(
      DisplayName.TryCreate(payload.DisplayName),
      payload.Description is null ? null : new Optional<Description>(Description.TryCreate(payload.Description.Value)),
      payload.ExpiresOn,
      payload.CustomAttributes is null ? null : CustomAttributesHelper.ToDictionary(payload.CustomAttributes),
      _applicationContext.Timestamp,
      _applicationContext.Party);

    await _apiKeyRepository.SaveAsync(apiKey, cancellationToken);

    return await _apiKeyQuerier.ReadAsync(apiKey, cancellationToken);
  }
}
