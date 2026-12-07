using Bogus;
using Krakenar.Builders;
using Krakenar.Contracts;
using Krakenar.Core.Realms;
using Moq;

namespace Krakenar.Core.Roles;

[Trait(Traits.Category, Categories.Unit)]
public class RoleManagerTests
{
  private readonly CancellationToken _cancellationToken = default;
  private readonly Faker _faker = new();

  private readonly Mock<IApplicationContext> _applicationContext = new();
  private readonly Mock<IRoleQuerier> _roleQuerier = new();
  private readonly Mock<IRoleRepository> _roleRepository = new();
  private readonly RoleManager _manager;

  public RoleManagerTests()
  {
    _manager = new RoleManager(_applicationContext.Object, _roleQuerier.Object, _roleRepository.Object);
    _applicationContext.SetupGet(x => x.Realm).Returns((Realm?)null);
    _roleRepository.Setup(x => x.LoadAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>())).ReturnsAsync((Role?)null);
    _roleRepository.Setup(x => x.LoadAsync(It.IsAny<string>(), It.IsAny<CancellationToken>())).ReturnsAsync((Role?)null);
  }

  [Fact(DisplayName = "EnsureUniqueAsync: it should not query when the unique name has not changed.")]
  public async Task Given_UniqueNameNotChanged_When_EnsureUniqueAsync_Then_NotQueried()
  {
    Role role = new RoleBuilder().WithUniqueName(_faker.Internet.UserName()).WithDisplayName(_faker.Commerce.Department()).Build();
    role.ClearChanges();
    role.Update(new Optional<DisplayName>(DisplayName.TryCreate(_faker.Name.JobTitle())), description: null, customAttributes: null);

    await _manager.EnsureUniqueAsync(role, _cancellationToken);

    _roleQuerier.Verify(x => x.FindIdAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact(DisplayName = "EnsureUniqueAsync: it should accept a unique name that is not used.")]
  public async Task Given_NotFound_When_EnsureUniqueAsync_Then_Accepted()
  {
    Role role = new RoleBuilder().WithUniqueName(UniqueName()).Build();
    _roleQuerier.Setup(x => x.FindIdAsync(role.UniqueName, _cancellationToken)).ReturnsAsync((Guid?)null);

    await _manager.EnsureUniqueAsync(role, _cancellationToken);

    _roleQuerier.Verify(x => x.FindIdAsync(role.UniqueName, _cancellationToken), Times.Once);
  }

  [Fact(DisplayName = "EnsureUniqueAsync: it should accept a unique name that already belongs to the role.")]
  public async Task Given_SameId_When_EnsureUniqueAsync_Then_Accepted()
  {
    Role role = new RoleBuilder().WithUniqueName(UniqueName()).Build();
    _roleQuerier.Setup(x => x.FindIdAsync(role.UniqueName, _cancellationToken)).ReturnsAsync(role.Id);

    await _manager.EnsureUniqueAsync(role, _cancellationToken);

    _roleQuerier.Verify(x => x.FindIdAsync(role.UniqueName, _cancellationToken), Times.Once);
  }

  [Fact(DisplayName = "EnsureUniqueAsync: it should throw UniqueNameAlreadyUsedException when another role uses the name.")]
  public async Task Given_Conflict_When_EnsureUniqueAsync_Then_UniqueNameAlreadyUsedException()
  {
    Realm realm = new RealmBuilder().WithId(_faker.Random.Guid()).Build();
    Role role = new RoleBuilder().WithUniqueName(UniqueName()).WithRealm(realm).Build();
    Guid conflictId = _faker.Random.Guid();
    _roleQuerier.Setup(x => x.FindIdAsync(role.UniqueName, _cancellationToken)).ReturnsAsync(conflictId);

    var exception = await Assert.ThrowsAsync<UniqueNameAlreadyUsedException>(
      () => _manager.EnsureUniqueAsync(role, _cancellationToken));

    Assert.Equal(realm.Id, exception.Data["RealmId"]);
    Assert.Equal(Role.EntityType, exception.Data["EntityType"]);
    Assert.Equal(role.Id, exception.Data["EntityId"]);
    Assert.Equal(conflictId, exception.Data["ConflictId"]);
    Assert.Equal(role.UniqueName, exception.Data["AttemptedValue"]);
    Assert.Equal(nameof(Role.UniqueName), exception.Data["PropertyName"]);
  }

  [Fact(DisplayName = "EnsureUniqueAsync: it should check the unique name from the latest change.")]
  public async Task Given_UniqueNameChanged_When_EnsureUniqueAsync_Then_LatestNameChecked()
  {
    Role role = new RoleBuilder().WithUniqueName("guest").Build();
    role.SetUniqueName(TestValues.UniqueName(" admin "));
    Guid conflictId = _faker.Random.Guid();
    _roleQuerier.Setup(x => x.FindIdAsync(role.UniqueName, _cancellationToken)).ReturnsAsync(conflictId);

    var exception = await Assert.ThrowsAsync<UniqueNameAlreadyUsedException>(
      () => _manager.EnsureUniqueAsync(role, _cancellationToken));

    Assert.Equal("admin", exception.Data["AttemptedValue"]);
    _roleQuerier.Verify(x => x.FindIdAsync("admin", _cancellationToken), Times.Once);
  }

  [Fact(DisplayName = "EnsureUniqueAsync: it should record a null realm when the role has none.")]
  public async Task Given_NoRealm_When_EnsureUniqueAsync_Then_RealmIdNull()
  {
    Role role = new RoleBuilder().WithUniqueName("admin").Build();
    Guid conflictId = _faker.Random.Guid();
    _roleQuerier.Setup(x => x.FindIdAsync(role.UniqueName, _cancellationToken)).ReturnsAsync(conflictId);

    var exception = await Assert.ThrowsAsync<UniqueNameAlreadyUsedException>(
      () => _manager.EnsureUniqueAsync(role, _cancellationToken));

    Assert.True(exception.Data.Contains("RealmId"));
    Assert.Null(exception.Data["RealmId"]);
  }

  [Fact(DisplayName = "EnsureUniqueAsync: it should query the stored casing rather than the normalized form.")]
  public async Task Given_CasedUniqueName_When_EnsureUniqueAsync_Then_OriginalCasingQueried()
  {
    Role role = new RoleBuilder().WithUniqueName("guest").Build();
    role.ClearChanges();
    role.SetUniqueName(TestValues.UniqueName("Admin"));
    _roleQuerier.Setup(x => x.FindIdAsync("Admin", _cancellationToken)).ReturnsAsync((Guid?)null);

    await _manager.EnsureUniqueAsync(role, _cancellationToken);

    _roleQuerier.Verify(x => x.FindIdAsync("Admin", _cancellationToken), Times.Once);
    _roleQuerier.Verify(x => x.FindIdAsync("ADMIN", It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact(DisplayName = "It should reject a unique name that is only white space.")]
  public void Given_EmptyUniqueName_When_ctor_Then_ValidationException()
  {
    FluentValidation.ValidationException exception = Assert.Throws<FluentValidation.ValidationException>(() => TestValues.UniqueName("   "));

    Assert.Contains(exception.Errors, error => error.ErrorCode == "NotEmptyValidator");
  }

  [Fact(DisplayName = "EnsureUniqueAsync: it should forward the cancellation token.")]
  public async Task Given_CancellationToken_When_EnsureUniqueAsync_Then_TokenForwarded()
  {
    using CancellationTokenSource source = new();
    CancellationToken cancellationToken = source.Token;
    Role role = new RoleBuilder().WithUniqueName("admin").Build();
    _roleQuerier.Setup(x => x.FindIdAsync(role.UniqueName, cancellationToken)).ReturnsAsync(role.Id);

    await _manager.EnsureUniqueAsync(role, cancellationToken);

    _roleQuerier.Verify(x => x.FindIdAsync(role.UniqueName, cancellationToken), Times.Once);
  }

  [Fact(DisplayName = "FindAsync: it should return the role loaded by identifier.")]
  public async Task Given_Id_When_FindAsync_Then_RoleReturned()
  {
    Role role = new RoleBuilder().WithUniqueName("admin").WithId(_faker.Random.Guid()).Build();
    _roleRepository.Setup(x => x.LoadAsync(role.Id, _cancellationToken)).ReturnsAsync(role);

    Role result = await _manager.FindAsync(role.Id.ToString(), "Role", _cancellationToken);

    Assert.Same(role, result);
    _roleRepository.Verify(x => x.LoadAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact(DisplayName = "FindAsync: it should prefer the identifier when the text is also a unique name.")]
  public async Task Given_IdAndUniqueName_When_FindAsync_Then_IdWins()
  {
    Guid id = _faker.Random.Guid();
    Role byId = new RoleBuilder().WithUniqueName("admin").WithId(id).Build();
    _roleRepository.Setup(x => x.LoadAsync(id, _cancellationToken)).ReturnsAsync(byId);

    Role result = await _manager.FindAsync(id.ToString(), "Role", _cancellationToken);

    Assert.Same(byId, result);
    _roleRepository.Verify(x => x.LoadAsync(id.ToString(), It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact(DisplayName = "FindAsync: it should fall back to the unique name when the identifier does not exist.")]
  public async Task Given_MissingId_When_FindAsync_Then_UniqueNameLoaded()
  {
    Guid id = _faker.Random.Guid();
    Role role = new RoleBuilder().WithUniqueName(id.ToString()).Build();
    _roleRepository.Setup(x => x.LoadAsync(id.ToString(), _cancellationToken)).ReturnsAsync(role);

    Role result = await _manager.FindAsync(id.ToString(), "Role", _cancellationToken);

    Assert.Same(role, result);
    _roleRepository.Verify(x => x.LoadAsync(id, _cancellationToken), Times.Once);
    _roleRepository.Verify(x => x.LoadAsync(id.ToString(), _cancellationToken), Times.Once);
  }

  [Fact(DisplayName = "FindAsync: it should return the role loaded by unique name.")]
  public async Task Given_UniqueName_When_FindAsync_Then_RoleReturned()
  {
    Role role = new RoleBuilder().WithUniqueName("admin").Build();
    _roleRepository.Setup(x => x.LoadAsync("admin", _cancellationToken)).ReturnsAsync(role);

    Role result = await _manager.FindAsync("admin", "UniqueName", _cancellationToken);

    Assert.Same(role, result);
    _roleRepository.Verify(x => x.LoadAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact(DisplayName = "FindAsync: it should keep the supplied text, including surrounding white space.")]
  public async Task Given_WhiteSpace_When_FindAsync_Then_RawTextQueried()
  {
    _roleRepository.Setup(x => x.LoadAsync("  admin  ", _cancellationToken)).ReturnsAsync((Role?)null);

    var exception = await Assert.ThrowsAsync<EntityNotFoundException>(
      () => _manager.FindAsync("  admin  ", "Role", _cancellationToken));

    Assert.Equal("  admin  ", exception.Data["AttemptedValue"]);
    _roleRepository.Verify(x => x.LoadAsync("  admin  ", _cancellationToken), Times.Once);
    _roleRepository.Verify(x => x.LoadAsync("admin", It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact(DisplayName = "FindAsync: it should parse an identifier surrounded by white space.")]
  public async Task Given_PaddedIdentifier_When_FindAsync_Then_IdLoaded()
  {
    Guid id = _faker.Random.Guid();
    Role role = new RoleBuilder().WithUniqueName("admin").WithId(id).Build();
    _roleRepository.Setup(x => x.LoadAsync(id, _cancellationToken)).ReturnsAsync(role);

    Role result = await _manager.FindAsync($"  {id}  ", "Role", _cancellationToken);

    Assert.Same(role, result);
  }

  [Fact(DisplayName = "FindAsync: it should throw EntityNotFoundException when the role was not found.")]
  public async Task Given_NotFound_When_FindAsync_Then_EntityNotFoundException()
  {
    Realm realm = new RealmBuilder().WithId(_faker.Random.Guid()).Build();
    _applicationContext.SetupGet(x => x.Realm).Returns(realm);

    var exception = await Assert.ThrowsAsync<EntityNotFoundException>(
      () => _manager.FindAsync("missing", "Role", _cancellationToken));

    Assert.Equal("The specified entity was not found.", exception.Message);
    Assert.Equal(realm.Id, exception.Data["RealmId"]);
    Assert.Equal(Role.EntityType, exception.Data["EntityType"]);
    Assert.Equal("missing", exception.Data["AttemptedValue"]);
    Assert.Equal("Role", exception.Data["PropertyName"]);
  }

  [Fact(DisplayName = "FindAsync: it should record a null realm when the application has none.")]
  public async Task Given_NoRealm_When_FindAsync_Then_RealmIdNull()
  {
    var exception = await Assert.ThrowsAsync<EntityNotFoundException>(
      () => _manager.FindAsync(string.Empty, "Role", _cancellationToken));

    Assert.True(exception.Data.Contains("RealmId"));
    Assert.Null(exception.Data["RealmId"]);
    Assert.Equal(string.Empty, exception.Data["AttemptedValue"]);
  }

  [Fact(DisplayName = "FindAsync: it should forward the cancellation token.")]
  public async Task Given_CancellationToken_When_FindAsync_Then_TokenForwarded()
  {
    using CancellationTokenSource source = new();
    CancellationToken cancellationToken = source.Token;
    Role role = new RoleBuilder().WithUniqueName("admin").Build();
    _roleRepository.Setup(x => x.LoadAsync("admin", cancellationToken)).ReturnsAsync(role);

    await _manager.FindAsync("admin", "Role", cancellationToken);

    _roleRepository.Verify(x => x.LoadAsync("admin", cancellationToken), Times.Once);
  }

  private string UniqueName() => _faker.Internet.UserName().Replace(" ", string.Empty);
}
