using Bogus;
using Krakenar.Builders;
using Krakenar.Contracts.Actors;
using Krakenar.Contracts.Users;
using Krakenar.Core.Actors;
using Krakenar.Core.Realms;
using Krakenar.Core.Roles;
using Moq;

namespace Krakenar.Core.Permissions;

[Trait(Traits.Category, Categories.Unit)]
public class PermissionServiceTests
{
  private readonly CancellationToken _cancellationToken = default;
  private readonly Faker _faker = new();

  private readonly Mock<IApplicationContext> _applicationContext = new();
  private readonly PermissionService _service;

  public PermissionServiceTests()
  {
    _service = new PermissionService(_applicationContext.Object);
  }

  [Fact(DisplayName = "CheckAsync: it should allow creating a role when the party is not realm-scoped.")]
  public async Task Given_CreateRole_When_CheckAsync_Then_Allowed()
  {
    ActingParty party = SystemParty();
    Setup(party, realm: null);

    await _service.CheckAsync(Actions.CreateRole, _cancellationToken);
  }

  [Fact(DisplayName = "CheckAsync: it should allow a subject that belongs to the application realm.")]
  public async Task Given_SubjectInRealm_When_CheckAsync_Then_Allowed()
  {
    Realm realm = new RealmBuilder().WithUniqueSlug(_faker.Internet.DomainWord()).Build();
    ActingParty party = new ActingPartyBuilder()
      .WithPrincipal(new ActorDtoBuilder().AsUser().WithDisplayName(_faker.Person.FullName).Build())
      .WithSubject(new UserDtoBuilder().WithRealmId(realm.Id).WithUniqueName(_faker.Internet.UserName()).Build())
      .Build();
    Setup(party, realm);

    await _service.CheckAsync(Actions.CreateRole, _cancellationToken);
  }

  [Theory(DisplayName = "CheckAsync: it should allow updating or deleting an entity in the application realm.")]
  [InlineData(Actions.Update)]
  [InlineData(Actions.Delete)]
  public async Task Given_RealmEntity_When_CheckAsync_Then_Allowed(string action)
  {
    Realm realm = new RealmBuilder().Build();
    Role role = new RoleBuilder().WithUniqueName(UniqueName()).WithRealm(realm).Build();
    Setup(SystemParty(), realm);

    await _service.CheckAsync(action, role, _cancellationToken);
  }

  [Fact(DisplayName = "CheckAsync: it should allow updating an entity when neither side has a realm.")]
  public async Task Given_NoRealm_When_CheckAsync_Then_Allowed()
  {
    Role role = new RoleBuilder().WithUniqueName(UniqueName()).Build();
    Setup(SystemParty(), realm: null);

    await _service.CheckAsync(Actions.Update, role, _cancellationToken);
  }

  [Fact(DisplayName = "CheckAsync: it should deny an action that is not allowed.")]
  public async Task Given_UnknownAction_When_CheckAsync_Then_PermissionDeniedException()
  {
    ActingParty party = SystemParty();
    Setup(party, realm: null);
    string action = _faker.Random.String2(8, "abcdefghijklmnopqrstuvwxyz");

    PermissionDeniedException exception = await Assert.ThrowsAsync<PermissionDeniedException>(
      () => _service.CheckAsync(action, _cancellationToken));

    Assert.Equal("The specified permission was denied.", exception.Message);
    Assert.Equal("SYSTEM", exception.Data["Principal"]);
    Assert.Null(exception.Data["Subject"]);
    Assert.Equal(action, exception.Data["Action"]);
    Assert.Null(exception.Data["Resource"]);
    Assert.True(exception.Data.Contains("RealmId"));
    Assert.Null(exception.Data["RealmId"]);
  }

  [Fact(DisplayName = "CheckAsync: it should deny an action that is not allowed on an entity.")]
  public async Task Given_UnknownEntityAction_When_CheckAsync_Then_PermissionDeniedException()
  {
    Realm realm = new RealmBuilder().Build();
    Role role = new RoleBuilder().WithUniqueName(UniqueName()).WithRealm(realm).Build();
    Setup(SystemParty(), realm);

    PermissionDeniedException exception = await Assert.ThrowsAsync<PermissionDeniedException>(
      () => _service.CheckAsync(Actions.CreateRole, role, _cancellationToken));

    Assert.Equal(role.GetEntityId().ToString(), exception.Data["Resource"]);
    Assert.Equal(realm.Id, exception.Data["RealmId"]);
  }

  [Fact(DisplayName = "CheckAsync: it should deny an entity that belongs to another realm.")]
  public async Task Given_OtherRealm_When_CheckAsync_Then_PermissionDeniedException()
  {
    Realm realm = new RealmBuilder().Build();
    Realm other = new RealmBuilder().Build();
    Role role = new RoleBuilder().WithUniqueName(UniqueName()).WithRealm(other).Build();
    Setup(SystemParty(), realm);

    PermissionDeniedException exception = await Assert.ThrowsAsync<PermissionDeniedException>(
      () => _service.CheckAsync(Actions.Delete, role, _cancellationToken));

    Assert.Equal(Actions.Delete, exception.Data["Action"]);
    Assert.Equal(role.GetEntityId().ToString(), exception.Data["Resource"]);
    Assert.Equal(realm.Id, exception.Data["RealmId"]);
  }

  [Fact(DisplayName = "CheckAsync: it should deny a resource that does not expose an entity.")]
  public async Task Given_UnsupportedResource_When_CheckAsync_Then_PermissionDeniedException()
  {
    Setup(SystemParty(), realm: null);

    PermissionDeniedException exception = await Assert.ThrowsAsync<PermissionDeniedException>(
      () => _service.CheckAsync(Actions.Update, _faker.Lorem.Word(), _cancellationToken));

    Assert.Null(exception.Data["Resource"]);
  }

  [Fact(DisplayName = "CheckAsync: it should deny a principal that belongs to a realm.")]
  public async Task Given_RealmPrincipal_When_CheckAsync_Then_PermissionDeniedException()
  {
    Guid realmId = _faker.Random.Guid();
    ActorDto principal = new ActorDtoBuilder().AsUser().WithRealmId(realmId).WithDisplayName(_faker.Person.FullName).Build();
    ActingParty party = new ActingPartyBuilder().WithPrincipal(principal).Build();
    Setup(party, realm: null);

    PermissionDeniedException exception = await Assert.ThrowsAsync<PermissionDeniedException>(
      () => _service.CheckAsync(Actions.CreateRole, _cancellationToken));

    Assert.Equal(principal.GetActorId(), exception.Data["Principal"]);
    Assert.Null(exception.Data["Subject"]);
  }

  [Fact(DisplayName = "CheckAsync: it should deny a subject outside the application realm.")]
  public async Task Given_SubjectOutsideRealm_When_CheckAsync_Then_PermissionDeniedException()
  {
    Realm realm = new RealmBuilder().Build();
    UserDto subject = new UserDtoBuilder().WithRealmId(_faker.Random.Guid()).WithUniqueName(_faker.Internet.UserName()).Build();
    ActingParty party = new ActingPartyBuilder()
      .WithPrincipal(new ActorDtoBuilder().AsSystem().Build())
      .WithSubject(subject)
      .Build();
    Setup(party, realm);

    PermissionDeniedException exception = await Assert.ThrowsAsync<PermissionDeniedException>(
      () => _service.CheckAsync(Actions.CreateRole, _cancellationToken));

    Assert.Equal("SYSTEM", exception.Data["Principal"]);
    Assert.Equal(subject.GetActorId(), exception.Data["Subject"]);
    Assert.Equal(realm.Id, exception.Data["RealmId"]);
  }

  [Fact(DisplayName = "CheckAsync: it should deny a subject without a realm when the application has one.")]
  public async Task Given_SubjectWithoutRealm_When_CheckAsync_Then_PermissionDeniedException()
  {
    Realm realm = new RealmBuilder().Build();
    ActingParty party = new ActingPartyBuilder()
      .WithPrincipal(new ActorDtoBuilder().AsSystem().Build())
      .WithSubject(new UserDtoBuilder().WithUniqueName(_faker.Internet.UserName()).Build())
      .Build();
    Setup(party, realm);

    await Assert.ThrowsAsync<PermissionDeniedException>(() => _service.CheckAsync(Actions.CreateRole, _cancellationToken));
  }

  [Theory(DisplayName = "CheckAsync: it should deny update, delete and realm creation when no resource is supplied.")]
  [InlineData(Actions.Update)]
  [InlineData(Actions.Delete)]
  [InlineData(Actions.CreateRealm)]
  public async Task Given_ActionWithoutResource_When_CheckAsync_Then_PermissionDeniedException(string action)
  {
    Setup(SystemParty(), realm: null);

    await Assert.ThrowsAsync<PermissionDeniedException>(() => _service.CheckAsync(action, _cancellationToken));
  }

  [Fact(DisplayName = "CheckAsync: it should deny a role that has no realm when the application has one.")]
  public async Task Given_RoleWithoutRealm_When_CheckAsync_Then_PermissionDeniedException()
  {
    Setup(SystemParty(), new RealmBuilder().Build());
    Role role = new RoleBuilder().WithUniqueName(UniqueName()).Build();

    await Assert.ThrowsAsync<PermissionDeniedException>(() => _service.CheckAsync(Actions.Update, role, _cancellationToken));
  }

  [Fact(DisplayName = "CheckAsync: it should deny the action when the subject matches the realm but the principal belongs to one.")]
  public async Task Given_RealmPrincipalAndMatchingSubject_When_CheckAsync_Then_PermissionDeniedException()
  {
    Realm realm = new RealmBuilder().Build();
    ActingParty party = new ActingPartyBuilder()
      .WithPrincipal(new ActorDtoBuilder().AsUser().WithRealmId(realm.Id).Build())
      .WithSubject(new UserDtoBuilder().WithRealmId(realm.Id).WithUniqueName(_faker.Internet.UserName()).Build())
      .Build();
    Setup(party, realm);

    await Assert.ThrowsAsync<PermissionDeniedException>(() => _service.CheckAsync(Actions.CreateRole, _cancellationToken));
  }

  [Fact(DisplayName = "CheckAsync: it should allow an entity whose realm identifier matches, even on another instance.")]
  public async Task Given_SameRealmId_When_CheckAsync_Then_Allowed()
  {
    Guid realmId = _faker.Random.Guid();
    Realm context = new RealmBuilder().WithId(realmId).Build();
    Realm roleRealm = new RealmBuilder().WithId(realmId).Build();
    Role role = new RoleBuilder().WithUniqueName(UniqueName()).WithRealm(roleRealm).Build();
    Setup(SystemParty(), context);

    await _service.CheckAsync(Actions.Delete, role, _cancellationToken);
    await _service.CheckAsync(Actions.Update, new NamedEntity(realmId), _cancellationToken);
  }

  private sealed class NamedEntity : IEntityProvider
  {
    public NamedEntity(Guid? realmId)
    {
      RealmId = realmId;
    }

    public Guid? RealmId { get; }

    public EntityId GetEntityId() => new("Widget", Guid.NewGuid(), RealmId);
  }

  private ActingParty SystemParty() => new ActingPartyBuilder().WithPrincipal(new ActorDtoBuilder().AsSystem().Build()).Build();

  private void Setup(ActingParty party, Realm? realm)
  {
    _applicationContext.SetupGet(x => x.Party).Returns(party);
    _applicationContext.SetupGet(x => x.Realm).Returns(realm);
  }

  private string UniqueName() => _faker.Internet.UserName().Replace(" ", string.Empty);
}
