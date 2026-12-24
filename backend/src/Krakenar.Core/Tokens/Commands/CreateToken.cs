using FluentValidation;
using Krakenar.Contracts.Tokens;
using Krakenar.Core.Contacts;
using Krakenar.Core.Cqrs;
using Krakenar.Core.Encryption;
using Krakenar.Core.Permissions;
using Krakenar.Core.Tokens.Validators;
using Logitar.Security.Claims;

namespace Krakenar.Core.Tokens.Commands;

public sealed record CreateTokenCommand(CreateTokenPayload Payload) : ICommand<CreatedToken>;

internal sealed class CreateTokenCommandHandler : ICommandHandler<CreateTokenCommand, CreatedToken>
{
  private readonly IApplicationContext _applicationContext;
  private readonly IEncryptionManager _encryptionManager;
  private readonly IPermissionService _permissionService;
  private readonly ITokenManager _tokenManager;

  public CreateTokenCommandHandler(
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

  public async Task<CreatedToken> HandleAsync(CreateTokenCommand command, CancellationToken cancellationToken)
  {
    CreateTokenPayload payload = command.Payload;
    new CreateTokenValidator().ValidateAndThrow(payload);

    await _permissionService.CheckAsync(Actions.CreateToken, cancellationToken);

    ClaimsIdentity subject = CreateSubject(payload);
    string secret = payload.Secret ?? _encryptionManager.Decrypt(_applicationContext.SigningKey.Value);
    CreateTokenOptions options = CreateOptions(payload);

    string createdToken = await _tokenManager.CreateAsync(subject, secret, options, cancellationToken);
    return new CreatedToken(createdToken);
  }

  private static ClaimsIdentity CreateSubject(CreateTokenPayload payload)
  {
    ClaimsIdentity subject = new();

    if (payload.IsConsumable)
    {
      subject.AddClaim(new Claim(Rfc7519ClaimNames.TokenId, Guid.NewGuid().ToString()));
    }

    if (!string.IsNullOrWhiteSpace(payload.Subject))
    {
      subject.AddClaim(new Claim(Rfc7519ClaimNames.Subject, payload.Subject.Trim()));
    }

    if (payload.Email is not null)
    {
      Email email = new(payload.Email.Address, payload.Email.IsVerified);
      subject.AddClaim(new Claim(Rfc7519ClaimNames.EmailAddress, email.Address));
      subject.AddClaim(new Claim(Rfc7519ClaimNames.IsEmailVerified, email.IsVerified.ToString()));
    }

    foreach (ClaimDto claim in payload.Claims)
    {
      subject.AddClaim(new Claim(claim.Name, claim.Value, claim.Type));
    }

    return subject;
  }

  private CreateTokenOptions CreateOptions(CreateTokenPayload payload)
  {
    CreateTokenOptions options = new();

    if (!string.IsNullOrWhiteSpace(payload.Algorithm))
    {
      options.SigningAlgorithm = payload.Algorithm.Trim();
    }

    if (!string.IsNullOrWhiteSpace(payload.Audience))
    {
      options.Audience = payload.Audience.Trim();
    }

    if (!string.IsNullOrWhiteSpace(payload.Issuer))
    {
      options.Issuer = payload.Issuer.Trim();
    }

    if (!string.IsNullOrWhiteSpace(payload.Type))
    {
      options.Type = payload.Type.Trim();
    }

    if (payload.LifetimeSeconds.HasValue)
    {
      options.Expires = _applicationContext.Timestamp.AddSeconds(payload.LifetimeSeconds.Value);
    }

    return options;
  }
}
