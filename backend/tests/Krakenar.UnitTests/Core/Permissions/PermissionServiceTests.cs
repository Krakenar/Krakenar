using Bogus;
using Krakenar.Builders;
using Krakenar.Core.Actors;
using Krakenar.Core.Realms;
using Krakenar.Core.Roles;
using Krakenar.Core.Users;
using Moq;

namespace Krakenar.Core.Permissions;

[Trait(Traits.Category, Categories.Unit)]
public class PermissionServiceTests
{
  private readonly CancellationToken _cancellationToken;
  private readonly Faker _faker = new();

  private readonly Mock<IApplicationContext> _applicationContext = new();
  private readonly PermissionService _service;

  public PermissionServiceTests()
  {
    _cancellationToken = default;
    _service = new PermissionService(_applicationContext.Object);
  }

  [Theory(DisplayName = "CheckAsync: it should allow resource-less create and token actions when the party is not realm-scoped.")]
  [InlineData(Actions.CreateApiKey)]
  [InlineData(Actions.CreateOneTimePassword)]
  [InlineData(Actions.CreateRealm)]
  [InlineData(Actions.CreateRole)]
  [InlineData(Actions.CreateTemplate)]
  [InlineData(Actions.CreateToken)]
  [InlineData(Actions.CreateUser)]
  [InlineData(Actions.ValidateToken)]
  public async Task Given_CreateAction_When_CheckAsync_Then_Allowed(string action)
  {
    ActingParty party = SystemParty();
    Setup(party, realm: null);

    await _service.CheckAsync(action, _cancellationToken);
  }

  [Fact(DisplayName = "CheckAsync: it should deny creating a user on an entity.")]
  public async Task Given_CreateUserOnEntity_When_CheckAsync_Then_PermissionDeniedException()
  {
    Realm realm = new RealmBuilder().Build();
    User user = new(UserId.NewId(realm.Id), TestValues.UniqueName(UniqueName()));
    Setup(SystemParty(), realm);

    PermissionDeniedException exception = await Assert.ThrowsAsync<PermissionDeniedException>(
      () => _service.CheckAsync(Actions.CreateUser, user, _cancellationToken));

    Assert.Equal(user.GetEntityKey().ToString(), exception.Data["Resource"]);
    Assert.Equal(realm.Id.ToGuid(), exception.Data["RealmId"]);
  }

  [Fact(DisplayName = "CheckAsync: it should allow a subject that belongs to the application realm.")]
  public async Task Given_SubjectInRealm_When_CheckAsync_Then_Allowed()
  {
    Realm realm = new RealmBuilder().WithUniqueSlug(_faker.Internet.DomainWord()).Build();
    ActingParty party = new ActingPartyBuilder()
      .WithPrincipal(new ActorId(UserId.NewId(null)))
      .WithSubject(UserId.NewId(realm.Id))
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
    Assert.Equal(ActorId.System.ToString(), exception.Data["Principal"]);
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

    Assert.Equal(role.GetEntityKey().ToString(), exception.Data["Resource"]);
    Assert.Equal(realm.Id.ToGuid(), exception.Data["RealmId"]);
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
    Assert.Equal(role.GetEntityKey().ToString(), exception.Data["Resource"]);
    Assert.Equal(realm.Id.ToGuid(), exception.Data["RealmId"]);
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
    RealmId realmId = RealmId.NewId();
    ActorId principal = new(UserId.NewId(realmId));
    ActingParty party = new ActingPartyBuilder().WithPrincipal(principal).Build();
    Setup(party, realm: null);

    PermissionDeniedException exception = await Assert.ThrowsAsync<PermissionDeniedException>(
      () => _service.CheckAsync(Actions.CreateRole, _cancellationToken));

    Assert.Equal(principal.ToString(), exception.Data["Principal"]);
    Assert.Null(exception.Data["Subject"]);
  }

  [Fact(DisplayName = "CheckAsync: it should deny a subject outside the application realm.")]
  public async Task Given_SubjectOutsideRealm_When_CheckAsync_Then_PermissionDeniedException()
  {
    Realm realm = new RealmBuilder().Build();
    ActorId principal = new(UserId.NewId(null));
    UserId subject = UserId.NewId(RealmId.NewId());
    ActingParty party = new ActingPartyBuilder()
      .WithPrincipal(principal)
      .WithSubject(subject)
      .Build();
    Setup(party, realm);

    PermissionDeniedException exception = await Assert.ThrowsAsync<PermissionDeniedException>(
      () => _service.CheckAsync(Actions.CreateRole, _cancellationToken));

    Assert.Equal(principal.ToString(), exception.Data["Principal"]);
    Assert.Equal(subject.ToString(), exception.Data["Subject"]);
    Assert.Equal(realm.Id.ToGuid(), exception.Data["RealmId"]);
  }

  [Fact(DisplayName = "CheckAsync: it should deny a subject without a realm when the application has one.")]
  public async Task Given_SubjectWithoutRealm_When_CheckAsync_Then_PermissionDeniedException()
  {
    Realm realm = new RealmBuilder().Build();
    ActingParty party = new ActingPartyBuilder()
      .WithPrincipal(new ActorId(UserId.NewId(null)))
      .WithSubject(UserId.NewId(null))
      .Build();
    Setup(party, realm);

    await Assert.ThrowsAsync<PermissionDeniedException>(() => _service.CheckAsync(Actions.CreateRole, _cancellationToken));
  }

  [Theory(DisplayName = "CheckAsync: it should deny update, delete, status changes and role assignment when no resource is supplied.")]
  [InlineData(Actions.Update)]
  [InlineData(Actions.Delete)]
  [InlineData(Actions.Disable)]
  [InlineData(Actions.Enable)]
  [InlineData(Actions.AssignRole)]
  [InlineData(Actions.UnassignRole)]
  [InlineData(Actions.SaveIdentifier)]
  [InlineData(Actions.RemoveIdentifier)]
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
      .WithPrincipal(new ActorId(UserId.NewId(realm.Id)))
      .WithSubject(UserId.NewId(realm.Id))
      .Build();
    Setup(party, realm);

    await Assert.ThrowsAsync<PermissionDeniedException>(() => _service.CheckAsync(Actions.CreateRole, _cancellationToken));
  }

  [Theory(DisplayName = "CheckAsync: it should allow assigning or unassigning a role on a user in the application realm.")]
  [InlineData(Actions.AssignRole)]
  [InlineData(Actions.UnassignRole)]
  public async Task Given_User_When_CheckAsync_Then_RoleChangeAllowed(string action)
  {
    Realm realm = new RealmBuilder().Build();
    User user = new(UserId.NewId(realm.Id), TestValues.UniqueName(UniqueName()));
    Setup(SystemParty(), realm);

    await _service.CheckAsync(action, user, _cancellationToken);
  }

  [Theory(DisplayName = "CheckAsync: it should deny assigning or unassigning a role on an entity that is not a user.")]
  [InlineData(Actions.AssignRole)]
  [InlineData(Actions.UnassignRole)]
  public async Task Given_Role_When_CheckAsync_Then_RoleChangeDenied(string action)
  {
    Realm realm = new RealmBuilder().Build();
    Role role = new RoleBuilder().WithUniqueName(UniqueName()).WithRealm(realm).Build();
    Setup(SystemParty(), realm);

    PermissionDeniedException exception = await Assert.ThrowsAsync<PermissionDeniedException>(
      () => _service.CheckAsync(action, role, _cancellationToken));

    Assert.Equal(action, exception.Data["Action"]);
    Assert.Equal(role.GetEntityKey().ToString(), exception.Data["Resource"]);
  }

  [Theory(DisplayName = "CheckAsync: it should allow saving or removing an identifier on a user in the application realm.")]
  [InlineData(Actions.SaveIdentifier)]
  [InlineData(Actions.RemoveIdentifier)]
  public async Task Given_User_When_CheckAsync_Then_IdentifierChangeAllowed(string action)
  {
    Realm realm = new RealmBuilder().Build();
    User user = new(UserId.NewId(realm.Id), TestValues.UniqueName(UniqueName()));
    Setup(SystemParty(), realm);

    await _service.CheckAsync(action, user, _cancellationToken);
  }

  [Theory(DisplayName = "CheckAsync: it should deny saving or removing an identifier on an entity that is not a user.")]
  [InlineData(Actions.SaveIdentifier)]
  [InlineData(Actions.RemoveIdentifier)]
  public async Task Given_Role_When_CheckAsync_Then_IdentifierChangeDenied(string action)
  {
    Realm realm = new RealmBuilder().Build();
    Role role = new RoleBuilder().WithUniqueName(UniqueName()).WithRealm(realm).Build();
    Setup(SystemParty(), realm);

    PermissionDeniedException exception = await Assert.ThrowsAsync<PermissionDeniedException>(
      () => _service.CheckAsync(action, role, _cancellationToken));

    Assert.Equal(action, exception.Data["Action"]);
    Assert.Equal(role.GetEntityKey().ToString(), exception.Data["Resource"]);
  }

  [Theory(DisplayName = "CheckAsync: it should allow disabling or enabling a user in the application realm.")]
  [InlineData(Actions.Disable)]
  [InlineData(Actions.Enable)]
  public async Task Given_User_When_CheckAsync_Then_StatusChangeAllowed(string action)
  {
    Realm realm = new RealmBuilder().Build();
    User user = new(UserId.NewId(realm.Id), TestValues.UniqueName(UniqueName()));
    Setup(SystemParty(), realm);

    await _service.CheckAsync(action, user, _cancellationToken);
  }

  [Theory(DisplayName = "CheckAsync: it should deny disabling or enabling an entity that is not a user.")]
  [InlineData(Actions.Disable)]
  [InlineData(Actions.Enable)]
  public async Task Given_Role_When_CheckAsync_Then_StatusChangeDenied(string action)
  {
    Realm realm = new RealmBuilder().Build();
    Role role = new RoleBuilder().WithUniqueName(UniqueName()).WithRealm(realm).Build();
    Setup(SystemParty(), realm);

    PermissionDeniedException exception = await Assert.ThrowsAsync<PermissionDeniedException>(
      () => _service.CheckAsync(action, role, _cancellationToken));

    Assert.Equal(action, exception.Data["Action"]);
    Assert.Equal(role.GetEntityKey().ToString(), exception.Data["Resource"]);
  }

  [Fact(DisplayName = "CheckAsync: it should allow disabling an entity whose type is User, even on another instance.")]
  public async Task Given_UserType_When_CheckAsync_Then_DisableAllowed()
  {
    Guid realmId = _faker.Random.Guid();
    Setup(SystemParty(), new RealmBuilder().WithId(realmId).Build());

    await _service.CheckAsync(Actions.Disable, new NamedEntity(realmId, User.EntityType), _cancellationToken);
  }

  [Fact(DisplayName = "CheckAsync: it should deny disabling an entity whose type differs only by case.")]
  public async Task Given_UserTypeCasing_When_CheckAsync_Then_PermissionDeniedException()
  {
    Guid realmId = _faker.Random.Guid();
    Setup(SystemParty(), new RealmBuilder().WithId(realmId).Build());

    await Assert.ThrowsAsync<PermissionDeniedException>(
      () => _service.CheckAsync(Actions.Enable, new NamedEntity(realmId, "user"), _cancellationToken));
  }

  [Fact(DisplayName = "CheckAsync: it should allow disabling a user when neither side has a realm.")]
  public async Task Given_UserWithoutRealm_When_CheckAsync_Then_DisableAllowed()
  {
    User user = new(UserId.NewId(realmId: null), TestValues.UniqueName(UniqueName()));
    Setup(SystemParty(), realm: null);

    await _service.CheckAsync(Actions.Disable, user, _cancellationToken);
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

  [Fact(DisplayName = "CheckAsync: it should allow Validate on OneTimePassword and deny it on other entity types.")]
  public async Task Given_ValidateAction_When_CheckAsync_Then_AllowedOnlyOnOneTimePassword()
  {
    Guid realmId = _faker.Random.Guid();
    Setup(SystemParty(), new RealmBuilder().WithId(realmId).Build());

    await _service.CheckAsync(Actions.Validate, new NamedEntity(realmId, "OneTimePassword"), _cancellationToken);
    await Assert.ThrowsAsync<PermissionDeniedException>(
      () => _service.CheckAsync(Actions.Validate, new NamedEntity(realmId, Role.EntityType), _cancellationToken));
  }

  private sealed class NamedEntity : IEntityProvider
  {
    public NamedEntity(Guid? realmId, string type = "Widget")
    {
      RealmId = realmId.HasValue ? new RealmId(realmId.Value) : null;
      Type = type;
    }

    public RealmId? RealmId { get; }
    public string Type { get; }

    public EntityKey GetEntityKey() => new(Type, Guid.NewGuid(), RealmId);
  }

  private static ActingParty SystemParty() => new ActingPartyBuilder().WithPrincipal(ActorId.System).Build();

  private void Setup(ActingParty party, Realm? realm)
  {
    _applicationContext.SetupGet(x => x.Party).Returns(party);
    _applicationContext.SetupGet(x => x.RealmId).Returns(realm?.Id);
  }

  private string UniqueName() => _faker.Internet.UserName().Replace(" ", string.Empty);
}
