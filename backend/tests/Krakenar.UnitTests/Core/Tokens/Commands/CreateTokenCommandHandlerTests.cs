using FluentValidation;
using Krakenar.Contracts.Contacts;
using Krakenar.Contracts.Tokens;
using Krakenar.Core.Actors;
using Krakenar.Core.Encryption;
using Krakenar.Core.Permissions;
using Logitar.Security.Claims;
using Moq;

namespace Krakenar.Core.Tokens.Commands;

[Trait(Traits.Category, Categories.Unit)]
public class CreateTokenCommandHandlerTests
{
  private readonly CancellationToken _cancellationToken = default;
  private readonly DateTime _now = new(2026, 12, 10, 12, 0, 0, DateTimeKind.Utc);
  private readonly ActingParty _party = new(ActorId.System, Subject: null);
  private readonly SigningKey _signingKey = new(new string('e', SigningKey.MinimumLength));

  private readonly Mock<IApplicationContext> _applicationContext = new();
  private readonly Mock<IEncryptionManager> _encryptionManager = new();
  private readonly Mock<IPermissionService> _permissionService = new();
  private readonly Mock<ITokenManager> _tokenManager = new();

  private readonly CreateTokenCommandHandler _handler;

  public CreateTokenCommandHandlerTests()
  {
    _handler = new CreateTokenCommandHandler(
      _applicationContext.Object,
      _encryptionManager.Object,
      _permissionService.Object,
      _tokenManager.Object);

    _applicationContext.SetupGet(x => x.Timestamp).Returns(_now);
    _applicationContext.SetupGet(x => x.SigningKey).Returns(_signingKey);
    _permissionService.Setup(x => x.CheckAsync(Actions.CreateToken, _cancellationToken)).Returns(Task.CompletedTask);
  }

  [Fact(DisplayName = "HandleAsync: it should create a token with an explicit secret, all options, and claims.")]
  public async Task Given_ExplicitSecret_When_HandleAsync_Then_TokenCreated()
  {
    string secret = new('s', SigningKey.MinimumLength);
    CreateTokenPayload payload = new()
    {
      IsConsumable = true,
      Algorithm = " HS512 ",
      Audience = " https://api.example.com ",
      Issuer = " https://auth.example.com ",
      LifetimeSeconds = 3600,
      Secret = secret,
      Type = " at+jwt ",
      Subject = " user-123 ",
      Email = new EmailPayload("user@example.com", isVerified: true),
      Claims = [new ClaimDto("role", "admin", ClaimValueTypes.String)]
    };

    ClaimsIdentity? capturedSubject = null;
    CreateTokenOptions? capturedOptions = null;

    _tokenManager.Setup(x => x.CreateAsync(It.IsAny<ClaimsIdentity>(), secret, It.IsAny<CreateTokenOptions>(), _cancellationToken))
      .Callback<ClaimsIdentity, string, CreateTokenOptions?, CancellationToken>((s, _, o, _) =>
      {
        capturedSubject = s;
        capturedOptions = o;
      })
      .ReturnsAsync("created-jwt");

    CreatedToken result = await _handler.HandleAsync(new CreateTokenCommand(payload), _cancellationToken);

    Assert.Equal("created-jwt", result.Token);
    _permissionService.Verify(x => x.CheckAsync(Actions.CreateToken, _cancellationToken), Times.Once);
    _encryptionManager.Verify(x => x.Decrypt(It.IsAny<string>()), Times.Never);

    Assert.NotNull(capturedOptions);
    Assert.Equal("HS512", capturedOptions.SigningAlgorithm);
    Assert.Equal("https://api.example.com", capturedOptions.Audience);
    Assert.Equal("https://auth.example.com", capturedOptions.Issuer);
    Assert.Equal("at+jwt", capturedOptions.Type);
    Assert.Equal(_now.AddSeconds(3600), capturedOptions.Expires);

    Assert.NotNull(capturedSubject);
    Assert.Contains(capturedSubject.Claims, c => c.Type == Rfc7519ClaimNames.TokenId && Guid.TryParse(c.Value, out _));
    Assert.Contains(capturedSubject.Claims, c => c.Type == Rfc7519ClaimNames.Subject && c.Value == "user-123");
    Assert.Contains(capturedSubject.Claims, c => c.Type == Rfc7519ClaimNames.EmailAddress && c.Value == "user@example.com");
    Assert.Contains(capturedSubject.Claims, c => c.Type == Rfc7519ClaimNames.IsEmailVerified && c.Value == bool.TrueString);
    Assert.Contains(capturedSubject.Claims, c => c.Type == "role" && c.Value == "admin" && c.ValueType == ClaimValueTypes.String);
  }

  [Fact(DisplayName = "HandleAsync: it should decrypt ApplicationContext.SigningKey when Secret is not provided.")]
  public async Task Given_NoSecret_When_HandleAsync_Then_DecryptsContextSigningKey()
  {
    string decrypted = new('d', SigningKey.MinimumLength);
    _encryptionManager.Setup(x => x.Decrypt(_signingKey.Value)).Returns(decrypted);
    _tokenManager.Setup(x => x.CreateAsync(It.IsAny<ClaimsIdentity>(), decrypted, It.IsAny<CreateTokenOptions>(), _cancellationToken))
      .ReturnsAsync("created-jwt");

    CreatedToken result = await _handler.HandleAsync(new CreateTokenCommand(new CreateTokenPayload()), _cancellationToken);

    Assert.Equal("created-jwt", result.Token);
    _encryptionManager.Verify(x => x.Decrypt(_signingKey.Value), Times.Once);
  }

  [Fact(DisplayName = "HandleAsync: it should throw ValidationException when the payload is invalid.")]
  public async Task Given_InvalidPayload_When_HandleAsync_Then_ValidationException()
  {
    CreateTokenPayload payload = new()
    {
      LifetimeSeconds = 0,
      Secret = "short",
      Email = new EmailPayload("not-an-email"),
      Claims = [new ClaimDto("", "")]
    };

    ValidationException exception = await Assert.ThrowsAsync<ValidationException>(
      () => _handler.HandleAsync(new CreateTokenCommand(payload), _cancellationToken));

    Assert.NotEmpty(exception.Errors);
    _tokenManager.Verify(x => x.CreateAsync(It.IsAny<ClaimsIdentity>(), It.IsAny<string>(), It.IsAny<CreateTokenOptions>(), It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact(DisplayName = "HandleAsync: it should throw PermissionDeniedException when permission is denied.")]
  public async Task Given_PermissionDenied_When_HandleAsync_Then_PermissionDeniedException()
  {
    _permissionService.Setup(x => x.CheckAsync(Actions.CreateToken, _cancellationToken))
      .ThrowsAsync(new PermissionDeniedException(_party, Actions.CreateToken, entity: null, realmId: null));

    await Assert.ThrowsAsync<PermissionDeniedException>(
      () => _handler.HandleAsync(new CreateTokenCommand(new CreateTokenPayload()), _cancellationToken));

    _tokenManager.Verify(x => x.CreateAsync(It.IsAny<ClaimsIdentity>(), It.IsAny<string>(), It.IsAny<CreateTokenOptions>(), It.IsAny<CancellationToken>()), Times.Never);
  }
}
