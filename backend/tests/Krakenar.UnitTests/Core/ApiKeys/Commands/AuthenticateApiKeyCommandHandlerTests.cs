using Krakenar.Builders;
using Krakenar.Contracts.ApiKeys;
using Krakenar.Core.Actors;
using Krakenar.Core.Passwords;
using Krakenar.Core.Permissions;
using Krakenar.Core.Realms;
using Moq;

namespace Krakenar.Core.ApiKeys.Commands;

[Trait(Traits.Category, Categories.Unit)]
public class AuthenticateApiKeyCommandHandlerTests
{
  private readonly CancellationToken _cancellationToken;

  private readonly Mock<IApiKeyQuerier> _apiKeyQuerier = new();
  private readonly Mock<IApiKeyRepository> _apiKeyRepository = new();
  private readonly Mock<IApplicationContext> _applicationContext = new();
  private readonly Mock<IPasswordManager> _passwordManager = new();
  private readonly Mock<IPermissionService> _permissionService = new();

  private readonly AuthenticateApiKeyCommandHandler _handler;
  private readonly DateTime _now = new(2026, 12, 10, 12, 0, 0, DateTimeKind.Utc);

  public AuthenticateApiKeyCommandHandlerTests()
  {
    _cancellationToken = default;
    _handler = new AuthenticateApiKeyCommandHandler(
      _apiKeyQuerier.Object,
      _apiKeyRepository.Object,
      _applicationContext.Object,
      _passwordManager.Object,
      _permissionService.Object);

    _applicationContext.SetupGet(x => x.Party).Returns(new ActingPartyBuilder().WithPrincipal(ActorId.System).Build());
    _applicationContext.SetupGet(x => x.RealmId).Returns((RealmId?)null);
    _applicationContext.SetupGet(x => x.Timestamp).Returns(_now);
    _permissionService.Setup(x => x.CheckAsync(Actions.Authenticate, It.IsAny<ApiKey>(), _cancellationToken)).Returns(Task.CompletedTask);
  }

  [Fact(DisplayName = "It should authenticate a valid API key.")]
  public async Task Given_ValidXApiKey_When_HandleAsync_Then_Authenticated()
  {
    string secret = Convert.ToBase64String(Enumerable.Repeat((byte)3, XApiKey.SecretLength).ToArray());
    ApiKey apiKey = new(ApiKeyId.NewId(null), new FakePassword("hashed"), new DisplayName("CI"));
    XApiKey xApiKey = new(apiKey.EntityId, secret);
    ApiKeyDto dto = new() { Id = apiKey.EntityId, DisplayName = "CI", AuthenticatedOn = _now };

    _apiKeyRepository.Setup(x => x.LoadAsync(apiKey.Id, _cancellationToken)).ReturnsAsync(apiKey);
    _passwordManager.Setup(x => x.Verify(secret, "hashed")).Returns(true);
    _apiKeyQuerier.Setup(x => x.ReadAsync(apiKey, _cancellationToken)).ReturnsAsync(dto);

    ApiKeyDto result = await _handler.HandleAsync(new AuthenticateApiKeyCommand(new AuthenticateApiKeyPayload(xApiKey.ToString())), _cancellationToken);

    Assert.Same(dto, result);
    _apiKeyRepository.Verify(x => x.AuthenticateAsync(apiKey, _cancellationToken), Times.Once);
  }

  [Fact(DisplayName = "It should throw ValidationException when XApiKey is blank.")]
  public async Task Given_BlankXApiKey_When_HandleAsync_Then_ValidationException()
  {
    await Assert.ThrowsAsync<FluentValidation.ValidationException>(
      () => _handler.HandleAsync(new AuthenticateApiKeyCommand(new AuthenticateApiKeyPayload("   ")), _cancellationToken));
  }

  [Fact(DisplayName = "It should throw InvalidXApiKeyException when XApiKey cannot be decoded.")]
  public async Task Given_MalformedXApiKey_When_HandleAsync_Then_InvalidXApiKeyException()
  {
    await Assert.ThrowsAsync<InvalidXApiKeyException>(
      () => _handler.HandleAsync(new AuthenticateApiKeyCommand(new AuthenticateApiKeyPayload(new string('x', XApiKey.EncodedLength))), _cancellationToken));
  }

  [Fact(DisplayName = "It should throw ApiKeyNotFoundException when the API key does not exist.")]
  public async Task Given_UnknownApiKey_When_HandleAsync_Then_ApiKeyNotFoundException()
  {
    string secret = Convert.ToBase64String(Enumerable.Repeat((byte)3, XApiKey.SecretLength).ToArray());
    XApiKey xApiKey = new(Guid.NewGuid(), secret);
    _apiKeyRepository.Setup(x => x.LoadAsync(It.IsAny<ApiKeyId>(), _cancellationToken)).ReturnsAsync((ApiKey?)null);

    await Assert.ThrowsAsync<ApiKeyNotFoundException>(
      () => _handler.HandleAsync(new AuthenticateApiKeyCommand(new AuthenticateApiKeyPayload(xApiKey.ToString())), _cancellationToken));
  }

  [Fact(DisplayName = "It should throw ApiKeyIsExpiredException when the API key is expired.")]
  public async Task Given_ExpiredApiKey_When_HandleAsync_Then_ApiKeyIsExpiredException()
  {
    string secret = Convert.ToBase64String(Enumerable.Repeat((byte)3, XApiKey.SecretLength).ToArray());
    ApiKey apiKey = new(ApiKeyId.NewId(null), new FakePassword("hashed"), new DisplayName("Expired"));
    apiKey.Update(null, null, new Contracts.Optional<DateTime?>(_now), null);
    XApiKey xApiKey = new(apiKey.EntityId, secret);
    _apiKeyRepository.Setup(x => x.LoadAsync(apiKey.Id, _cancellationToken)).ReturnsAsync(apiKey);

    await Assert.ThrowsAsync<ApiKeyIsExpiredException>(
      () => _handler.HandleAsync(new AuthenticateApiKeyCommand(new AuthenticateApiKeyPayload(xApiKey.ToString())), _cancellationToken));
  }

  [Fact(DisplayName = "It should throw IncorrectApiKeySecretException when the secret does not match.")]
  public async Task Given_WrongSecret_When_HandleAsync_Then_IncorrectApiKeySecretException()
  {
    string secret = Convert.ToBase64String(Enumerable.Repeat((byte)3, XApiKey.SecretLength).ToArray());
    ApiKey apiKey = new(ApiKeyId.NewId(null), new FakePassword("hashed"), new DisplayName("CI"));
    XApiKey xApiKey = new(apiKey.EntityId, secret);
    _apiKeyRepository.Setup(x => x.LoadAsync(apiKey.Id, _cancellationToken)).ReturnsAsync(apiKey);
    _passwordManager.Setup(x => x.Verify(secret, "hashed")).Returns(false);

    await Assert.ThrowsAsync<IncorrectApiKeySecretException>(
      () => _handler.HandleAsync(new AuthenticateApiKeyCommand(new AuthenticateApiKeyPayload(xApiKey.ToString())), _cancellationToken));

    _apiKeyRepository.Verify(x => x.AuthenticateAsync(It.IsAny<ApiKey>(), It.IsAny<CancellationToken>()), Times.Never);
  }
}
