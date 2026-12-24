using FluentValidation;
using Krakenar.Contracts.Contacts;
using Krakenar.Contracts.Tokens;
using Krakenar.Core.Cqrs;
using Krakenar.Core.Encryption;
using Krakenar.Core.Permissions;
using Krakenar.Core.Tokens.Validators;
using Logitar.Security.Claims;

namespace Krakenar.Core.Tokens.Commands;

public sealed record ValidateTokenCommand(ValidateTokenPayload Payload) : ICommand<ValidatedToken>;

internal sealed class ValidateTokenCommandHandler : ICommandHandler<ValidateTokenCommand, ValidatedToken>
{
  private readonly IApplicationContext _applicationContext;
  private readonly IEncryptionManager _encryptionManager;
  private readonly IPermissionService _permissionService;
  private readonly ITokenManager _tokenManager;

  public ValidateTokenCommandHandler(
    IApplicationContext applicationContext,
    IEncryptionManager encryptionManager,
    IPermissionService permissionService,
    ITokenManager tokenManager)
  {
    _applicationContext = applicationContext;
    _encryptionManager = encryptionManager;
    _permissionService = permissionService;
    _tokenManager = tokenManager;
  }

  public async Task<ValidatedToken> HandleAsync(ValidateTokenCommand command, CancellationToken cancellationToken)
  {
    ValidateTokenPayload payload = command.Payload;
    new ValidateTokenValidator().ValidateAndThrow(payload);

    await _permissionService.CheckAsync(Actions.ValidateToken, cancellationToken);

    string secret = payload.Secret ?? _encryptionManager.Decrypt(_applicationContext.SigningKey.Value);
    ValidateTokenOptions options = CreateOptions(payload);

    ClaimsPrincipal principal = await _tokenManager.ValidateAsync(payload.Token, secret, options, cancellationToken);
    return CreateResult(principal);
  }

  private static ValidateTokenOptions CreateOptions(ValidateTokenPayload payload)
  {
    ValidateTokenOptions options = new()
    {
      Consume = payload.Consume
    };

    if (!string.IsNullOrWhiteSpace(payload.Audience))
    {
      options.ValidAudiences.Add(payload.Audience.Trim());
    }

    if (!string.IsNullOrWhiteSpace(payload.Issuer))
    {
      options.ValidIssuers.Add(payload.Issuer.Trim());
    }

    if (!string.IsNullOrWhiteSpace(payload.Type))
    {
      options.ValidTypes.Add(payload.Type.Trim());
    }

    return options;
  }

  private static ValidatedToken CreateResult(ClaimsPrincipal principal)
  {
    ValidatedToken result = new();

    string? emailAddress = null;
    bool? isEmailVerified = null;
    foreach (Claim claim in principal.Claims)
    {
      switch (claim.Type)
      {
        case Rfc7519ClaimNames.EmailAddress:
          emailAddress = claim.Value;
          break;
        case Rfc7519ClaimNames.IsEmailVerified:
          isEmailVerified = bool.Parse(claim.Value);
          break;
        case Rfc7519ClaimNames.Subject:
          result.Subject = claim.Value;
          break;
        default:
          result.Claims.Add(new ClaimDto(claim.Type, claim.Value, claim.ValueType));
          break;
      }
    }

    if (emailAddress is not null)
    {
      result.Email = new EmailDto(emailAddress)
      {
        IsVerified = isEmailVerified ?? false
      };
    }
    else if (isEmailVerified.HasValue)
    {
      result.Claims.Add(new ClaimDto(Rfc7519ClaimNames.IsEmailVerified, isEmailVerified.Value.ToString()));
    }

    return result;
  }
}
