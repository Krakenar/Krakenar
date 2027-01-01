using FluentValidation;
using Krakenar.Contracts.Tokens;
using Krakenar.Core.Actors;
using Krakenar.Core.Permissions;
using Logitar.Security.Claims;
using Moq;

namespace Krakenar.Core.Tokens.Commands;

[Trait(Traits.Category, Categories.Unit)]
public class ValidateTokenCommandHandlerTests
{
  private readonly CancellationToken _cancellationToken;
  private readonly ActingParty _party = new(ActorId.System, Subject: null);
  private readonly SigningKey _signingKey = new(new string('e', SigningKey.MinimumLength));
  private readonly string _baseUrl = "https://localhost";

  private readonly Mock<IApplicationContext> _applicationContext = new();
  private readonly Mock<IPermissionService> _permissionService = new();
  private readonly Mock<ITokenManager> _tokenManager = new();

  private readonly ValidateTokenCommandHandler _handler;

  public ValidateTokenCommandHandlerTests()
  {
    _cancellationToken = default;
    _handler = new ValidateTokenCommandHandler(
      _applicationContext.Object,
      _permissionService.Object,
      _tokenManager.Object);

    _applicationContext.SetupGet(x => x.SigningKey).Returns(_signingKey);
    _applicationContext.SetupGet(x => x.BaseUrl).Returns(_baseUrl);
    _permissionService.Setup(x => x.CheckAsync(Actions.ValidateToken, _cancellationToken)).Returns(Task.CompletedTask);
  }

  [Fact(DisplayName = "HandleAsync: it should validate a token with an explicit secret and map subject, email, and claims.")]
  public async Task Given_ExplicitSecret_When_HandleAsync_Then_TokenValidated()
  {
    string secret = new('s', SigningKey.MinimumLength);
    ValidateTokenPayload payload = new("jwt-token")
    {
      Consume = true,
      Audience = " https://api.example.com ",
      Issuer = " https://auth.example.com ",
      Secret = secret,
      Type = " at+jwt "
    };

    ClaimsPrincipal principal = new(new ClaimsIdentity(
    [
      new Claim(Rfc7519ClaimNames.Subject, "user-123"),
      new Claim(Rfc7519ClaimNames.EmailAddress, "user@example.com"),
      new Claim(Rfc7519ClaimNames.IsEmailVerified, bool.TrueString),
      new Claim("role", "admin", ClaimValueTypes.String)
    ]));

    ValidateTokenOptions? capturedOptions = null;

    _tokenManager.Setup(x => x.ValidateAsync("jwt-token", secret, It.IsAny<ValidateTokenOptions>(), _cancellationToken))
      .Callback<string, string, ValidateTokenOptions?, CancellationToken>((_, _, o, _) => capturedOptions = o)
      .ReturnsAsync(principal);

    ValidatedToken result = await _handler.HandleAsync(new ValidateTokenCommand(payload), _cancellationToken);

    _permissionService.Verify(x => x.CheckAsync(Actions.ValidateToken, _cancellationToken), Times.Once);

    Assert.NotNull(capturedOptions);
    Assert.True(capturedOptions.Consume);
    Assert.Equal(["https://api.example.com"], capturedOptions.ValidAudiences);
    Assert.Equal(["https://auth.example.com"], capturedOptions.ValidIssuers);
    Assert.Equal(["at+jwt"], capturedOptions.ValidTypes);

    Assert.Equal("user-123", result.Subject);
    Assert.NotNull(result.Email);
    Assert.Equal("user@example.com", result.Email.Address);
    Assert.True(result.Email.IsVerified);
    ClaimDto claim = Assert.Single(result.Claims);
    Assert.Equal("role", claim.Name);
    Assert.Equal("admin", claim.Value);
    Assert.Equal(ClaimValueTypes.String, claim.Type);
  }

  [Fact(DisplayName = "HandleAsync: it should use ApplicationContext.SigningKey when Secret is not provided and preserve orphan IsEmailVerified.")]
  public async Task Given_NoSecretAndIsEmailVerifiedWithoutEmail_When_HandleAsync_Then_UsesContextSigningKeyAndPreservesClaim()
  {
    ValidateTokenPayload payload = new("jwt-token");
    ClaimsPrincipal principal = new(new ClaimsIdentity(
    [
      new Claim(Rfc7519ClaimNames.IsEmailVerified, bool.TrueString)
    ]));

    _tokenManager.Setup(x => x.ValidateAsync("jwt-token", _signingKey.Value, It.IsAny<ValidateTokenOptions>(), _cancellationToken))
      .ReturnsAsync(principal);

    ValidatedToken result = await _handler.HandleAsync(new ValidateTokenCommand(payload), _cancellationToken);

    _tokenManager.Verify(x => x.ValidateAsync("jwt-token", _signingKey.Value, It.Is<ValidateTokenOptions>(options =>
      options.ValidAudiences.SequenceEqual(new[] { _baseUrl })
      && options.ValidIssuers.SequenceEqual(new[] { _baseUrl })), _cancellationToken), Times.Once);
    Assert.Null(result.Email);
    ClaimDto claim = Assert.Single(result.Claims);
    Assert.Equal(Rfc7519ClaimNames.IsEmailVerified, claim.Name);
    Assert.Equal(bool.TrueString, claim.Value);
  }

  [Fact(DisplayName = "HandleAsync: it should throw ValidationException when the payload is invalid.")]
  public async Task Given_InvalidPayload_When_HandleAsync_Then_ValidationException()
  {
    ValidateTokenPayload payload = new("") { Secret = "short" };

    ValidationException exception = await Assert.ThrowsAsync<ValidationException>(
      () => _handler.HandleAsync(new ValidateTokenCommand(payload), _cancellationToken));

    Assert.NotEmpty(exception.Errors);
    _tokenManager.Verify(x => x.ValidateAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<ValidateTokenOptions>(), It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact(DisplayName = "HandleAsync: it should throw PermissionDeniedException when permission is denied.")]
  public async Task Given_PermissionDenied_When_HandleAsync_Then_PermissionDeniedException()
  {
    _permissionService.Setup(x => x.CheckAsync(Actions.ValidateToken, _cancellationToken))
      .ThrowsAsync(new PermissionDeniedException(_party, Actions.ValidateToken, entity: null, realmId: null));

    await Assert.ThrowsAsync<PermissionDeniedException>(
      () => _handler.HandleAsync(new ValidateTokenCommand(new ValidateTokenPayload("jwt-token")), _cancellationToken));

    _tokenManager.Verify(x => x.ValidateAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<ValidateTokenOptions>(), It.IsAny<CancellationToken>()), Times.Never);
  }
}
