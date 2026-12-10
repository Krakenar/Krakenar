using Bogus;
using Krakenar.Builders;
using Krakenar.Contracts;
using Krakenar.Contracts.ApiKeys;
using Krakenar.Core.Actors;
using Krakenar.Core.Passwords;
using Krakenar.Core.Permissions;
using Krakenar.Core.Realms;
using Moq;

namespace Krakenar.Core.ApiKeys.Commands;

[Trait(Traits.Category, Categories.Unit)]
public class CreateOrReplaceApiKeyCommandHandlerTests
{
  private readonly CancellationToken _cancellationToken = default;
  private readonly Faker _faker = new();

  private readonly Mock<IApiKeyQuerier> _apiKeyQuerier = new();
  private readonly Mock<IApiKeyRepository> _apiKeyRepository = new();
  private readonly Mock<IApplicationContext> _applicationContext = new();
  private readonly Mock<IPasswordManager> _passwordManager = new();
  private readonly Mock<IPermissionService> _permissionService = new();

  private readonly CreateOrReplaceApiKeyCommandHandler _handler;
  private readonly ActingParty _party;

  public CreateOrReplaceApiKeyCommandHandlerTests()
  {
    _handler = new CreateOrReplaceApiKeyCommandHandler(
      _apiKeyQuerier.Object,
      _apiKeyRepository.Object,
      _applicationContext.Object,
      _passwordManager.Object,
      _permissionService.Object);

    _party = new ActingPartyBuilder().WithPrincipal(ActorId.System).Build();
    _applicationContext.SetupGet(x => x.Party).Returns(_party);
    _applicationContext.SetupGet(x => x.RealmId).Returns((RealmId?)null);
    _applicationContext.SetupGet(x => x.Timestamp).Returns(DateTime.UtcNow);
    _permissionService.Setup(x => x.CheckAsync(It.IsAny<string>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
    _permissionService.Setup(x => x.CheckAsync(It.IsAny<string>(), It.IsAny<object?>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
    _apiKeyRepository.Setup(x => x.LoadAsync(It.IsAny<ApiKeyId>(), _cancellationToken)).ReturnsAsync((ApiKey?)null);
  }

  [Fact(DisplayName = "It should create an API key and return its XApiKey.")]
  public async Task Given_NewApiKey_When_HandleAsync_Then_CreatedWithXApiKey()
  {
    string secret = Convert.ToBase64String(Enumerable.Repeat((byte)5, XApiKey.SecretLength).ToArray());
    FakePassword password = new("hashed", secret);
    _passwordManager
      .Setup(x => x.GenerateBase64(XApiKey.SecretLength, out It.Ref<string>.IsAny))
      .Returns((int _, out string generated) =>
      {
        generated = secret;
        return password;
      });

    ApiKey? saved = null;
    _apiKeyRepository.Setup(x => x.SaveAsync(It.IsAny<ApiKey>(), _cancellationToken))
      .Callback<ApiKey, CancellationToken>((apiKey, _) => saved = apiKey)
      .Returns(Task.CompletedTask);
    _apiKeyQuerier.Setup(x => x.ReadAsync(It.IsAny<ApiKey>(), _cancellationToken))
      .ReturnsAsync((ApiKey apiKey, CancellationToken _) => new ApiKeyDto { Id = apiKey.EntityId, DisplayName = apiKey.DisplayName.Value });

    CreateOrReplaceApiKeyPayload payload = new("Integration Key")
    {
      Description = "Used by CI",
      CustomAttributes = [new CustomAttributeDto("scope", "ci")]
    };

    CreateOrReplaceApiKeyResult result = await _handler.HandleAsync(new CreateOrReplaceApiKeyCommand(payload, Id: null), _cancellationToken);

    Assert.True(result.Created);
    Assert.NotNull(saved);
    Assert.Equal(new XApiKey(saved.EntityId, secret).ToString(), result.ApiKey.XApiKey);
    _permissionService.Verify(x => x.CheckAsync(Actions.CreateApiKey, _cancellationToken), Times.Once);
  }

  [Fact(DisplayName = "It should replace an existing API key without returning a new XApiKey.")]
  public async Task Given_ExistingApiKey_When_HandleAsync_Then_ReplacedWithoutXApiKey()
  {
    ApiKey existing = new(ApiKeyId.NewId(null), new FakePassword("hashed"), new DisplayName("Old Name"));
    _apiKeyRepository.Setup(x => x.LoadAsync(existing.Id, _cancellationToken)).ReturnsAsync(existing);
    _apiKeyQuerier.Setup(x => x.ReadAsync(existing, _cancellationToken)).ReturnsAsync(new ApiKeyDto { Id = existing.EntityId, DisplayName = "New Name" });

    CreateOrReplaceApiKeyPayload payload = new("New Name");
    CreateOrReplaceApiKeyResult result = await _handler.HandleAsync(new CreateOrReplaceApiKeyCommand(payload, existing.EntityId), _cancellationToken);

    Assert.False(result.Created);
    Assert.Null(result.ApiKey.XApiKey);
    Assert.Equal("New Name", existing.DisplayName.Value);
    _permissionService.Verify(x => x.CheckAsync(Actions.Update, existing, _cancellationToken), Times.Once);
    _passwordManager.Verify(x => x.GenerateBase64(It.IsAny<int>(), out It.Ref<string>.IsAny), Times.Never);
  }

  [Fact(DisplayName = "It should throw ValidationException when the payload is invalid.")]
  public async Task Given_InvalidPayload_When_HandleAsync_Then_ValidationException()
  {
    CreateOrReplaceApiKeyPayload payload = new("   ")
    {
      CustomAttributes = [new CustomAttributeDto("123_invalid", string.Empty)]
    };

    var exception = await Assert.ThrowsAsync<FluentValidation.ValidationException>(
      () => _handler.HandleAsync(new CreateOrReplaceApiKeyCommand(payload, Id: null), _cancellationToken));

    Assert.Contains(exception.Errors, e => e.PropertyName == "DisplayName");
    _apiKeyRepository.Verify(x => x.SaveAsync(It.IsAny<ApiKey>(), It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact(DisplayName = "It should not create an API key when permission is denied.")]
  public async Task Given_PermissionDenied_When_HandleAsync_Then_NotSaved()
  {
    _permissionService.Setup(x => x.CheckAsync(Actions.CreateApiKey, _cancellationToken))
      .ThrowsAsync(new PermissionDeniedException(_party, Actions.CreateApiKey, entity: null, realmId: null));

    await Assert.ThrowsAsync<PermissionDeniedException>(
      () => _handler.HandleAsync(new CreateOrReplaceApiKeyCommand(new CreateOrReplaceApiKeyPayload("Key"), Id: null), _cancellationToken));

    _apiKeyRepository.Verify(x => x.SaveAsync(It.IsAny<ApiKey>(), It.IsAny<CancellationToken>()), Times.Never);
  }
}
