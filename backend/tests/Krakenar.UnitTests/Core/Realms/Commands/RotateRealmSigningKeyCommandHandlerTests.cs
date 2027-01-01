using Bogus;
using Krakenar.Builders;
using Krakenar.Contracts.Realms;
using Krakenar.Core.Actors;
using Krakenar.Core.Encryption;
using Krakenar.Core.Permissions;
using Krakenar.Core.Tokens;
using Moq;

namespace Krakenar.Core.Realms.Commands;

[Trait(Traits.Category, Categories.Unit)]
public class RotateRealmSigningKeyCommandHandlerTests
{
  private readonly CancellationToken _cancellationToken;
  private readonly Faker _faker = new();

  private readonly Mock<IApplicationContext> _applicationContext = new();
  private readonly Mock<IEncryptionManager> _encryptionManager = new();
  private readonly Mock<IPermissionService> _permissionService = new();
  private readonly Mock<IRealmQuerier> _realmQuerier = new();
  private readonly Mock<IRealmRepository> _realmRepository = new();
  private readonly Mock<ITokenManager> _tokenManager = new();

  private readonly RotateRealmSigningKeyCommandHandler _handler;
  private readonly ActingParty _party;

  public RotateRealmSigningKeyCommandHandlerTests()
  {
    _cancellationToken = default;
    _handler = new RotateRealmSigningKeyCommandHandler(
      _applicationContext.Object,
      _encryptionManager.Object,
      _permissionService.Object,
      _realmQuerier.Object,
      _realmRepository.Object,
      _tokenManager.Object);

    _party = new ActingPartyBuilder().Build();
    _applicationContext.SetupGet(x => x.Party).Returns(_party);
    _applicationContext.SetupGet(x => x.Timestamp).Returns(DateTime.UtcNow);
    _permissionService.Setup(x => x.CheckAsync(Actions.RotateSigningKey, It.IsAny<Realm>(), _cancellationToken)).Returns(Task.CompletedTask);
    _realmRepository.Setup(x => x.LoadAsync(It.IsAny<RealmId>(), _cancellationToken)).ReturnsAsync((Realm?)null);
  }

  [Fact(DisplayName = "It should rotate the realm signing key.")]
  public async Task Given_Realm_When_HandleAsync_Then_SigningKeyRotated()
  {
    Realm realm = new RealmBuilder().WithUniqueSlug(_faker.Internet.DomainWord()).Build();
    string secret = new('s', SigningKey.MinimumLength);
    SigningKey newKey = new(new string('e', SigningKey.MinimumLength));
    _realmRepository.Setup(x => x.LoadAsync(realm.Id, _cancellationToken)).ReturnsAsync(realm);
    _tokenManager.Setup(x => x.GenerateSecret()).Returns(secret);
    _encryptionManager.Setup(x => x.Encrypt(secret)).Returns(newKey.Value);
    RealmDto dto = new()
    {
      Id = realm.Id.ToGuid(),
      UniqueSlug = realm.UniqueSlug.Value
    };
    _realmQuerier.Setup(x => x.ReadAsync(realm, _cancellationToken)).ReturnsAsync(dto);

    RealmDto result = await _handler.HandleAsync(new RotateRealmSigningKeyCommand(realm.Id.ToGuid()), _cancellationToken);

    Assert.Same(dto, result);
    Assert.Equal(newKey.Value, realm.SigningKey.Value);
    _permissionService.Verify(x => x.CheckAsync(Actions.RotateSigningKey, realm, _cancellationToken), Times.Once);
    _tokenManager.Verify(x => x.GenerateSecret(), Times.Once);
    _encryptionManager.Verify(x => x.Encrypt(secret), Times.Once);
    _realmRepository.Verify(x => x.SaveAsync(realm, _cancellationToken), Times.Once);
    _realmQuerier.Verify(x => x.ReadAsync(realm, _cancellationToken), Times.Once);
  }

  [Fact(DisplayName = "It should throw EntityNotFoundException when the realm was not found.")]
  public async Task Given_NotFound_When_HandleAsync_Then_EntityNotFoundException()
  {
    Guid id = _faker.Random.Guid();
    RealmId realmId = new(id);

    EntityNotFoundException exception = await Assert.ThrowsAsync<EntityNotFoundException>(
      () => _handler.HandleAsync(new RotateRealmSigningKeyCommand(id), _cancellationToken));

    Assert.Equal(Realm.EntityType, exception.Data["EntityType"]);
    Assert.Equal(id.ToString(), exception.Data["AttemptedValue"]);
    _realmRepository.Verify(x => x.LoadAsync(realmId, _cancellationToken), Times.Once);
    _permissionService.Verify(x => x.CheckAsync(It.IsAny<string>(), It.IsAny<object?>(), It.IsAny<CancellationToken>()), Times.Never);
    _tokenManager.Verify(x => x.GenerateSecret(), Times.Never);
    _encryptionManager.Verify(x => x.Encrypt(It.IsAny<string>()), Times.Never);
    _realmRepository.Verify(x => x.SaveAsync(It.IsAny<Realm>(), It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact(DisplayName = "It should not rotate the signing key when the permission is denied.")]
  public async Task Given_PermissionDenied_When_HandleAsync_Then_NotRotated()
  {
    Realm realm = new RealmBuilder().WithUniqueSlug("acme").Build();
    SigningKey originalKey = realm.SigningKey;
    _realmRepository.Setup(x => x.LoadAsync(realm.Id, _cancellationToken)).ReturnsAsync(realm);
    _permissionService.Setup(x => x.CheckAsync(Actions.RotateSigningKey, realm, _cancellationToken))
      .ThrowsAsync(new PermissionDeniedException(_party, Actions.RotateSigningKey, realm.GetEntityKey(), realmId: null));

    await Assert.ThrowsAsync<PermissionDeniedException>(
      () => _handler.HandleAsync(new RotateRealmSigningKeyCommand(realm.Id.ToGuid()), _cancellationToken));

    Assert.Same(originalKey, realm.SigningKey);
    _tokenManager.Verify(x => x.GenerateSecret(), Times.Never);
    _encryptionManager.Verify(x => x.Encrypt(It.IsAny<string>()), Times.Never);
    _realmRepository.Verify(x => x.SaveAsync(It.IsAny<Realm>(), It.IsAny<CancellationToken>()), Times.Never);
    _realmQuerier.Verify(x => x.ReadAsync(It.IsAny<Realm>(), It.IsAny<CancellationToken>()), Times.Never);
  }
}
