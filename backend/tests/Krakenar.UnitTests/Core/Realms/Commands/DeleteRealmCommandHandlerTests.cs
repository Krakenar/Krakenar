using Bogus;
using Krakenar.Builders;
using Krakenar.Contracts.Realms;
using Krakenar.Core.Actors;
using Krakenar.Core.Permissions;
using Moq;

namespace Krakenar.Core.Realms.Commands;

[Trait(Traits.Category, Categories.Unit)]
public class DeleteRealmCommandHandlerTests
{
  private readonly CancellationToken _cancellationToken;
  private readonly Faker _faker = new();

  private readonly Mock<IApplicationContext> _applicationContext = new();
  private readonly Mock<IPermissionService> _permissionService = new();
  private readonly Mock<IRealmQuerier> _realmQuerier = new();
  private readonly Mock<IRealmRepository> _realmRepository = new();

  private readonly DeleteRealmCommandHandler _handler;
  private readonly ActingParty _party;

  public DeleteRealmCommandHandlerTests()
  {
    _cancellationToken = default;
    _handler = new DeleteRealmCommandHandler(
      _applicationContext.Object,
      _permissionService.Object,
      _realmQuerier.Object,
      _realmRepository.Object);

    _party = new ActingPartyBuilder().Build();
    _applicationContext.SetupGet(x => x.Party).Returns(_party);
    _permissionService.Setup(x => x.CheckAsync(Actions.Delete, It.IsAny<Realm>(), _cancellationToken)).Returns(Task.CompletedTask);
    _realmRepository.Setup(x => x.LoadAsync(It.IsAny<RealmId>(), _cancellationToken)).ReturnsAsync((Realm?)null);
  }

  [Fact(DisplayName = "It should delete the realm.")]
  public async Task Given_Realm_When_HandleAsync_Then_Deleted()
  {
    Realm realm = new RealmBuilder().WithUniqueSlug(_faker.Internet.DomainWord()).Build();
    _realmRepository.Setup(x => x.LoadAsync(realm.Id, _cancellationToken)).ReturnsAsync(realm);
    RealmDto dto = new()
    {
      Id = realm.Id.ToGuid(),
      UniqueSlug = realm.UniqueSlug.Value
    };
    _realmQuerier.Setup(x => x.ReadAsync(realm, _cancellationToken)).ReturnsAsync(dto);

    RealmDto? result = await _handler.HandleAsync(new DeleteRealmCommand(realm.Id.ToGuid()), _cancellationToken);

    Assert.Same(dto, result);
    Assert.True(realm.IsDeleted);
    _permissionService.Verify(x => x.CheckAsync(Actions.Delete, realm, _cancellationToken), Times.Once);
    _realmQuerier.Verify(x => x.ReadAsync(realm, _cancellationToken), Times.Once);
    _realmRepository.Verify(x => x.SaveAsync(realm, _cancellationToken), Times.Once);
  }

  [Fact(DisplayName = "It should throw EntityNotFoundException when the realm was not found.")]
  public async Task Given_NotFound_When_HandleAsync_Then_EntityNotFoundException()
  {
    Guid id = _faker.Random.Guid();
    RealmId realmId = new(id);

    var exception = await Assert.ThrowsAsync<EntityNotFoundException>(() => _handler.HandleAsync(new DeleteRealmCommand(id), _cancellationToken));
    Assert.Equal(Realm.EntityType, exception.Data["EntityType"]);
    Assert.Equal(id.ToString(), exception.Data["AttemptedValue"]);

    _realmRepository.Verify(x => x.LoadAsync(realmId, _cancellationToken), Times.Once);
    _permissionService.Verify(x => x.CheckAsync(It.IsAny<string>(), It.IsAny<object?>(), It.IsAny<CancellationToken>()), Times.Never);
    _realmRepository.Verify(x => x.SaveAsync(It.IsAny<Realm>(), It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact(DisplayName = "It should not remove the realm when the permission is denied.")]
  public async Task Given_PermissionDenied_When_HandleAsync_Then_NotRemoved()
  {
    Realm realm = new RealmBuilder().WithUniqueSlug("acme").Build();
    _realmRepository.Setup(x => x.LoadAsync(realm.Id, _cancellationToken)).ReturnsAsync(realm);
    _permissionService.Setup(x => x.CheckAsync(Actions.Delete, realm, _cancellationToken))
      .ThrowsAsync(new PermissionDeniedException(_party, Actions.Delete, realm.GetEntityKey(), realmId: null));

    await Assert.ThrowsAsync<PermissionDeniedException>(() => _handler.HandleAsync(new DeleteRealmCommand(realm.Id.ToGuid()), _cancellationToken));

    Assert.False(realm.IsDeleted);
    _realmQuerier.Verify(x => x.ReadAsync(It.IsAny<Realm>(), It.IsAny<CancellationToken>()), Times.Never);
    _realmRepository.Verify(x => x.SaveAsync(It.IsAny<Realm>(), It.IsAny<CancellationToken>()), Times.Never);
  }
}
