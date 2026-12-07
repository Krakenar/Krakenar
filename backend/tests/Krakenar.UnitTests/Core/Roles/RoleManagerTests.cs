using Bogus;
using Krakenar.Builders;
using Krakenar.Core.Realms;
using Moq;

namespace Krakenar.Core.Roles;

[Trait(Traits.Category, Categories.Unit)]
public class RoleManagerTests
{
  private readonly CancellationToken _cancellationToken = default;
  private readonly Faker _faker = new();

  private readonly Mock<IRoleQuerier> _roleQuerier = new();
  private readonly RoleManager _manager;

  public RoleManagerTests()
  {
    _manager = new RoleManager(_roleQuerier.Object);
  }

  [Fact(DisplayName = "EnsureUniqueAsync: it should not query when the unique name has not changed.")]
  public async Task Given_UniqueNameNotChanged_When_EnsureUniqueAsync_Then_NotQueried()
  {
    Role role = new RoleBuilder().WithUniqueName(_faker.Internet.UserName()).WithDisplayName(_faker.Commerce.Department()).Build();
    role.ClearChanges();
    role.Update(new Contracts.Optional<string>(_faker.Name.JobTitle()), description: null, customAttributes: null);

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
    role.SetUniqueName(" admin ");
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
    role.SetUniqueName("Admin");
    _roleQuerier.Setup(x => x.FindIdAsync("Admin", _cancellationToken)).ReturnsAsync((Guid?)null);

    await _manager.EnsureUniqueAsync(role, _cancellationToken);

    _roleQuerier.Verify(x => x.FindIdAsync("Admin", _cancellationToken), Times.Once);
    _roleQuerier.Verify(x => x.FindIdAsync("ADMIN", It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact(DisplayName = "EnsureUniqueAsync: it should query an empty unique name.")]
  public async Task Given_EmptyUniqueName_When_EnsureUniqueAsync_Then_EmptyQueried()
  {
    Role role = new("   ");
    _roleQuerier.Setup(x => x.FindIdAsync(string.Empty, _cancellationToken)).ReturnsAsync((Guid?)null);

    await _manager.EnsureUniqueAsync(role, _cancellationToken);

    _roleQuerier.Verify(x => x.FindIdAsync(string.Empty, _cancellationToken), Times.Once);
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

  private string UniqueName() => _faker.Internet.UserName().Replace(" ", string.Empty);
}
