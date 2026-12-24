using FluentValidation;
using Krakenar.Contracts.ApiKeys;
using Krakenar.Core.ApiKeys.Validators;
using Krakenar.Core.Cqrs;
using Krakenar.Core.Passwords;
using Krakenar.Core.Permissions;

namespace Krakenar.Core.ApiKeys.Commands;

public sealed record AuthenticateApiKeyCommand(AuthenticateApiKeyPayload Payload) : ICommand<ApiKeyDto>;

internal sealed class AuthenticateApiKeyCommandHandler : ICommandHandler<AuthenticateApiKeyCommand, ApiKeyDto>
{
  private readonly IApiKeyQuerier _apiKeyQuerier;
  private readonly IApiKeyRepository _apiKeyRepository;
  private readonly IApplicationContext _applicationContext;
  private readonly IPasswordManager _passwordManager;
  private readonly IPermissionService _permissionService;

  public AuthenticateApiKeyCommandHandler(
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

  public async Task<ApiKeyDto> HandleAsync(AuthenticateApiKeyCommand command, CancellationToken cancellationToken)
  {
    AuthenticateApiKeyPayload payload = command.Payload;
    new AuthenticateApiKeyValidator().ValidateAndThrow(payload);

    XApiKey xApiKey;
    try
    {
      xApiKey = XApiKey.Decode(payload.XApiKey);
    }
    catch (Exception innerException)
    {
      throw new InvalidXApiKeyException(innerException);
    }

    ApiKeyId apiKeyId = new(_applicationContext.RealmId, xApiKey.ApiKeyId);
    ApiKey apiKey = await _apiKeyRepository.LoadAsync(apiKeyId, cancellationToken)
      ?? throw new ApiKeyNotFoundException(apiKeyId);
    await _permissionService.CheckAsync(Actions.Authenticate, apiKey, cancellationToken);

    if (apiKey.IsExpired(_applicationContext.Timestamp))
    {
      throw new ApiKeyIsExpiredException(apiKey);
    }
    if (!_passwordManager.Verify(xApiKey.Secret, apiKey.SecretHash))
    {
      throw new IncorrectApiKeySecretException(apiKey);
    }

    await _apiKeyRepository.AuthenticateAsync(apiKey, cancellationToken);

    return await _apiKeyQuerier.ReadAsync(apiKey, cancellationToken);
  }
}
