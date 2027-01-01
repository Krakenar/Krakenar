using Bogus;
using Krakenar.Builders;
using Krakenar.Contracts;
using Krakenar.Contracts.Realms;
using Krakenar.Core.Actors;
using Krakenar.Core.Permissions;
using Moq;

namespace Krakenar.Core.Realms.Commands;

[Trait(Traits.Category, Categories.Unit)]
public class UpdateRealmCommandHandlerTests
{
  private readonly CancellationToken _cancellationToken;
  private readonly Faker _faker = new();

  private readonly Mock<IApplicationContext> _applicationContext = new();
  private readonly Mock<IPermissionService> _permissionService = new();
  private readonly Mock<IRealmManager> _realmManager = new();
  private readonly Mock<IRealmQuerier> _realmQuerier = new();
  private readonly Mock<IRealmRepository> _realmRepository = new();

  private readonly UpdateRealmCommandHandler _handler;
  private readonly ActingParty _party;

  public UpdateRealmCommandHandlerTests()
  {
    _cancellationToken = default;
    _handler = new UpdateRealmCommandHandler(
      _applicationContext.Object,
      _permissionService.Object,
      _realmManager.Object,
      _realmQuerier.Object,
      _realmRepository.Object);

    _party = new ActingPartyBuilder().Build();
    _applicationContext.SetupGet(x => x.Party).Returns(_party);
    _permissionService.Setup(x => x.CheckAsync(It.IsAny<string>(), It.IsAny<object?>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
    _realmManager.Setup(x => x.SaveAsync(It.IsAny<Realm>(), _cancellationToken)).Returns(Task.CompletedTask);
    _realmRepository.Setup(x => x.LoadAsync(It.IsAny<RealmId>(), _cancellationToken)).ReturnsAsync((Realm?)null);
  }

  [Fact(DisplayName = "It should throw EntityNotFoundException when the realm was not found.")]
  public async Task Given_NotFound_When_HandleAsync_Then_EntityNotFoundException()
  {
    Guid id = _faker.Random.Guid();
    RealmId realmId = new(id);

    var exception = await Assert.ThrowsAsync<EntityNotFoundException>(
      () => _handler.HandleAsync(new UpdateRealmCommand(id, new UpdateRealmPayload()), _cancellationToken));

    Assert.Equal(Realm.EntityType, exception.Data["EntityType"]);
    Assert.Equal(id.ToString(), exception.Data["AttemptedValue"]);
    _permissionService.Verify(x => x.CheckAsync(It.IsAny<string>(), It.IsAny<object?>(), It.IsAny<CancellationToken>()), Times.Never);
    _realmManager.Verify(x => x.SaveAsync(It.IsAny<Realm>(), It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact(DisplayName = "It should keep the realm unchanged when the payload does not request a change.")]
  public async Task Given_BlankChanges_When_HandleAsync_Then_RealmUnchanged()
  {
    Realm realm = new RealmBuilder().WithUniqueSlug("acme").Build();
    realm.Update(
      new Optional<DisplayName>(new DisplayName("Acme")),
      new Optional<Description>(new Description("The Acme realm.")),
      url: null,
      uniqueNameSettings: null,
      passwordSettings: null,
      requireUniqueEmail: null,
      requireConfirmedAccount: null,
      customAttributes: null,
      updatedOn: null,
      party: _party);
    _realmRepository.Setup(x => x.LoadAsync(realm.Id, _cancellationToken)).ReturnsAsync(realm);
    _realmQuerier.Setup(x => x.ReadAsync(realm, _cancellationToken)).ReturnsAsync(new RealmDto { Id = realm.Id.ToGuid() });

    UpdateRealmPayload payload = new()
    {
      UniqueSlug = "   ",
      DisplayName = null,
      Description = null,
      Url = null,
      UniqueNameSettings = null,
      PasswordSettings = null,
      RequireUniqueEmail = null,
      RequireConfirmedAccount = null,
      CustomAttributes = null
    };
    Assert.NotNull(await _handler.HandleAsync(new UpdateRealmCommand(realm.Id.ToGuid(), payload), _cancellationToken));

    Assert.Equal("acme", realm.UniqueSlug.Value);
    Assert.Equal("Acme", realm.DisplayName?.Value);
    Assert.Equal("The Acme realm.", realm.Description?.Value);
    Assert.Empty(realm.CustomAttributes);
    _realmManager.Verify(x => x.SaveAsync(realm, _cancellationToken), Times.Once);
  }
}
