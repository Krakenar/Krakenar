using FluentValidation;
using Krakenar.Contracts;
using Krakenar.Contracts.ApiKeys;
using Krakenar.Core.ApiKeys.Validators;
using Krakenar.Core.Cqrs;
using Krakenar.Core.Passwords;
using Krakenar.Core.Permissions;

namespace Krakenar.Core.ApiKeys.Commands;

public sealed record CreateOrReplaceApiKeyCommand(CreateOrReplaceApiKeyPayload Payload, Guid? Id) : ICommand<CreateOrReplaceApiKeyResult>;

internal sealed class CreateOrReplaceApiKeyCommandHandler : ICommandHandler<CreateOrReplaceApiKeyCommand, CreateOrReplaceApiKeyResult>
{
  private readonly IApiKeyQuerier _apiKeyQuerier;
  private readonly IApiKeyRepository _apiKeyRepository;
  private readonly IApplicationContext _applicationContext;
  private readonly IPasswordManager _passwordManager;
  private readonly IPermissionService _permissionService;

  public CreateOrReplaceApiKeyCommandHandler(
    IApiKeyQuerier apiKeyQuerier,
    IApiKeyRepository apiKeyRepository,
    IApplicationContext applicationContext,
    IPasswordManager passwordManager,
    IPermissionService permissionService)
  {
    _apiKeyQuerier = apiKeyQuerier;
    _apiKeyRepository = apiKeyRepository;
    _applicationContext = applicationContext;
    _passwordManager = passwordManager;
    _permissionService = permissionService;
  }

  public async Task<CreateOrReplaceApiKeyResult> HandleAsync(CreateOrReplaceApiKeyCommand command, CancellationToken cancellationToken)
  {
    CreateOrReplaceApiKeyPayload payload = command.Payload;
    new CreateOrReplaceApiKeyValidator().ValidateAndThrow(payload);

    ApiKeyId apiKeyId = ApiKeyId.NewId(_applicationContext.RealmId);
    ApiKey? apiKey = null;
    if (command.Id.HasValue)
    {
      apiKeyId = new ApiKeyId(_applicationContext.RealmId, command.Id.Value);
      apiKey = await _apiKeyRepository.LoadAsync(apiKeyId, cancellationToken);
    }

    DisplayName displayName = new(payload.DisplayName);

    bool created = false;
    string? secretString = null;
    if (apiKey is null)
    {
      await _permissionService.CheckAsync(Actions.CreateApiKey, cancellationToken);

      Password secretHash = _passwordManager.GenerateBase64(XApiKey.SecretLength, out secretString);
      apiKey = new ApiKey(apiKeyId, secretHash, displayName, _applicationContext.Timestamp, _applicationContext.Party);
      created = true;
    }
    else
    {
      await _permissionService.CheckAsync(Actions.Update, apiKey, cancellationToken);
    }

    apiKey.Update(
      displayName,
      new Optional<Description>(Description.TryCreate(payload.Description)),
      new Optional<DateTime?>(payload.ExpiresOn),
      CustomAttributesHelper.ToDictionary(payload.CustomAttributes),
      _applicationContext.Timestamp,
      _applicationContext.Party);

    await _apiKeyRepository.SaveAsync(apiKey, cancellationToken);

    ApiKeyDto dto = await _apiKeyQuerier.ReadAsync(apiKey, cancellationToken);
    if (secretString is not null)
    {
      dto.XApiKey = new XApiKey(apiKey.EntityId, secretString).ToString();
    }
    return new CreateOrReplaceApiKeyResult(dto, created);
  }
}
