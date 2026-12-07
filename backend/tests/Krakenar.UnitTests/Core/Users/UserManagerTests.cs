using Bogus;
using Krakenar.Builders;
using Krakenar.Contracts;
using Krakenar.Contracts.Contacts;
using Krakenar.Core.Realms;
using Moq;

namespace Krakenar.Core.Users;

[Trait(Traits.Category, Categories.Unit)]
public class UserManagerTests
{
  private readonly CancellationToken _cancellationToken = default;
  private readonly Faker _faker = new();

  private readonly Mock<IApplicationContext> _applicationContext = new();
  private readonly Mock<IUserQuerier> _userQuerier = new();
  private readonly UserManager _manager;

  public UserManagerTests()
  {
    _manager = new UserManager(_applicationContext.Object, _userQuerier.Object);
    _applicationContext.SetupGet(x => x.RequireUniqueEmail).Returns(false);
    _userQuerier.Setup(x => x.FindIdAsync(It.IsAny<string>(), It.IsAny<CancellationToken>())).ReturnsAsync((Guid?)null);
    _userQuerier.Setup(x => x.FindIdAsync(It.IsAny<CustomIdentifierDto>(), It.IsAny<CancellationToken>())).ReturnsAsync((Guid?)null);
    _userQuerier.Setup(x => x.FindIdsAsync(It.IsAny<IEmail>(), It.IsAny<CancellationToken>())).ReturnsAsync(Array.Empty<Guid>());
  }

  [Fact(DisplayName = "EnsureUniqueAsync: it should not query when the unique name has not changed.")]
  public async Task Given_UniqueNameNotChanged_When_EnsureUniqueAsync_Then_NotQueried()
  {
    User user = new UserBuilder().WithUniqueName(_faker.Internet.UserName()).WithFirstName(_faker.Name.FirstName()).Build();
    user.ClearChanges();
    user.Update(null, null, new Optional<PersonName>(PersonName.TryCreate(_faker.Name.LastName())), null, null, null, null, null, null, null, null, null);

    await _manager.EnsureUniqueAsync(user, _cancellationToken);

    _userQuerier.Verify(x => x.FindIdAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact(DisplayName = "EnsureUniqueAsync: it should accept a unique name that is not used.")]
  public async Task Given_NotFound_When_EnsureUniqueAsync_Then_Accepted()
  {
    User user = new UserBuilder().WithUniqueName(UniqueName()).Build();

    await _manager.EnsureUniqueAsync(user, _cancellationToken);

    _userQuerier.Verify(x => x.FindIdAsync(user.UniqueName, _cancellationToken), Times.Once);
  }

  [Fact(DisplayName = "EnsureUniqueAsync: it should accept a unique name that already belongs to the user.")]
  public async Task Given_SameId_When_EnsureUniqueAsync_Then_Accepted()
  {
    User user = new UserBuilder().WithUniqueName(UniqueName()).Build();
    _userQuerier.Setup(x => x.FindIdAsync(user.UniqueName, _cancellationToken)).ReturnsAsync(user.Id);

    await _manager.EnsureUniqueAsync(user, _cancellationToken);

    _userQuerier.Verify(x => x.FindIdAsync(user.UniqueName, _cancellationToken), Times.Once);
  }

  [Fact(DisplayName = "EnsureUniqueAsync: it should throw UniqueNameAlreadyUsedException when another user uses the name.")]
  public async Task Given_Conflict_When_EnsureUniqueAsync_Then_UniqueNameAlreadyUsedException()
  {
    Realm realm = new RealmBuilder().WithId(_faker.Random.Guid()).Build();
    User user = new UserBuilder().WithUniqueName(UniqueName()).WithRealm(realm).Build();
    Guid conflictId = _faker.Random.Guid();
    _userQuerier.Setup(x => x.FindIdAsync(user.UniqueName, _cancellationToken)).ReturnsAsync(conflictId);

    var exception = await Assert.ThrowsAsync<UniqueNameAlreadyUsedException>(
      () => _manager.EnsureUniqueAsync(user, _cancellationToken));

    Assert.Equal(realm.Id, exception.Data["RealmId"]);
    Assert.Equal(User.EntityType, exception.Data["EntityType"]);
    Assert.Equal(user.Id, exception.Data["EntityId"]);
    Assert.Equal(conflictId, exception.Data["ConflictId"]);
    Assert.Equal(user.UniqueName, exception.Data["AttemptedValue"]);
    Assert.Equal(nameof(User.UniqueName), exception.Data["PropertyName"]);
  }

  [Fact(DisplayName = "EnsureUniqueAsync: it should check the unique name from the latest change.")]
  public async Task Given_UniqueNameChanged_When_EnsureUniqueAsync_Then_LatestNameChecked()
  {
    User user = new UserBuilder().WithUniqueName("guest").Build();
    user.SetUniqueName(TestValues.UniqueName(" admin "));
    Guid conflictId = _faker.Random.Guid();
    _userQuerier.Setup(x => x.FindIdAsync(user.UniqueName, _cancellationToken)).ReturnsAsync(conflictId);

    var exception = await Assert.ThrowsAsync<UniqueNameAlreadyUsedException>(
      () => _manager.EnsureUniqueAsync(user, _cancellationToken));

    Assert.Equal("admin", exception.Data["AttemptedValue"]);
    _userQuerier.Verify(x => x.FindIdAsync("admin", _cancellationToken), Times.Once);
  }

  [Fact(DisplayName = "EnsureUniqueAsync: it should query the stored casing rather than the normalized form.")]
  public async Task Given_CasedUniqueName_When_EnsureUniqueAsync_Then_OriginalCasingQueried()
  {
    User user = new UserBuilder().WithUniqueName("guest").Build();
    user.ClearChanges();
    user.SetUniqueName(TestValues.UniqueName("Admin"));
    _userQuerier.Setup(x => x.FindIdAsync("Admin", _cancellationToken)).ReturnsAsync((Guid?)null);

    await _manager.EnsureUniqueAsync(user, _cancellationToken);

    _userQuerier.Verify(x => x.FindIdAsync("Admin", _cancellationToken), Times.Once);
    _userQuerier.Verify(x => x.FindIdAsync("ADMIN", It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact(DisplayName = "EnsureUniqueAsync: it should still accept the unique name when a unique email is required.")]
  public async Task Given_UniqueEmailRequired_When_EnsureUniqueAsync_Then_UniqueNameChecked()
  {
    _applicationContext.SetupGet(x => x.RequireUniqueEmail).Returns(true);
    User user = new UserBuilder().WithUniqueName("admin").WithEmail(new EmailPayload("ada@example.com")).Build();
    _userQuerier.Setup(x => x.FindIdAsync(user.UniqueName, _cancellationToken)).ReturnsAsync((Guid?)null);

    await _manager.EnsureUniqueAsync(user, _cancellationToken);

    _userQuerier.Verify(x => x.FindIdAsync("admin", _cancellationToken), Times.Once);
  }

  [Fact(DisplayName = "EnsureUniqueAsync: it should throw CustomIdentifierAlreadyUsedException when another user owns the identifier.")]
  public async Task Given_IdentifierConflict_When_EnsureUniqueAsync_Then_CustomIdentifierAlreadyUsedException()
  {
    Realm realm = new RealmBuilder().WithId(_faker.Random.Guid()).Build();
    _applicationContext.SetupGet(x => x.Realm).Returns(realm);
    User user = new UserBuilder().WithUniqueName(UniqueName()).WithRealm(realm).Build();
    user.ClearChanges();
    user.SetIdentifier(TestValues.CustomIdentifier("Google", "123"));
    Guid conflictId = _faker.Random.Guid();
    _userQuerier.Setup(x => x.FindIdAsync(It.Is<CustomIdentifierDto>(identifier => identifier.Key == "Google" && identifier.Value == "123"), _cancellationToken))
      .ReturnsAsync(conflictId);

    CustomIdentifierAlreadyUsedException exception = await Assert.ThrowsAsync<CustomIdentifierAlreadyUsedException>(
      () => _manager.EnsureUniqueAsync(user, _cancellationToken));

    Assert.Equal("The specified custom identifier is already used.", exception.Message);
    Assert.Equal(realm.Id, exception.Data["RealmId"]);
    Assert.Equal(User.EntityType, exception.Data["EntityType"]);
    Assert.Equal(user.Id, exception.Data["EntityId"]);
    Assert.Equal(conflictId, exception.Data["ConflictId"]);
    Assert.Equal("Google", exception.Data["AttemptedKey"]);
    Assert.Equal("123", exception.Data["AttemptedValue"]);
  }

  [Fact(DisplayName = "EnsureUniqueAsync: it should accept an identifier that already belongs to the user.")]
  public async Task Given_SameIdentifierOwner_When_EnsureUniqueAsync_Then_Accepted()
  {
    User user = new UserBuilder().WithUniqueName(UniqueName()).Build();
    user.ClearChanges();
    user.SetIdentifier(TestValues.CustomIdentifier("Google", "123"));
    _userQuerier.Setup(x => x.FindIdAsync(It.IsAny<CustomIdentifierDto>(), _cancellationToken)).ReturnsAsync(user.Id);

    await _manager.EnsureUniqueAsync(user, _cancellationToken);

    _userQuerier.Verify(x => x.FindIdAsync(It.IsAny<CustomIdentifierDto>(), _cancellationToken), Times.Once);
  }

  [Fact(DisplayName = "EnsureUniqueAsync: it should not query an identifier that was removed.")]
  public async Task Given_RemovedIdentifier_When_EnsureUniqueAsync_Then_NotQueried()
  {
    User user = new UserBuilder().WithUniqueName(UniqueName()).Build();
    user.SetIdentifier(TestValues.CustomIdentifier("Google", "123"));
    user.ClearChanges();
    user.RemoveIdentifier(new Identifier("Google"));

    await _manager.EnsureUniqueAsync(user, _cancellationToken);

    _userQuerier.Verify(x => x.FindIdAsync(It.IsAny<CustomIdentifierDto>(), It.IsAny<CancellationToken>()), Times.Never);
    _userQuerier.Verify(x => x.FindIdAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact(DisplayName = "EnsureUniqueAsync: it should reject an email that is already used when a unique email is required.")]
  public async Task Given_EmailConflict_When_EnsureUniqueAsync_Then_EmailAddressAlreadyUsedException()
  {
    Realm realm = new RealmBuilder().WithId(_faker.Random.Guid()).Build();
    _applicationContext.SetupGet(x => x.Realm).Returns(realm);
    _applicationContext.SetupGet(x => x.RequireUniqueEmail).Returns(true);
    User user = new UserBuilder().WithUniqueName("admin").WithRealm(realm).WithEmail(new EmailPayload("ada@example.com", isVerified: true)).Build();
    Guid conflictId = _faker.Random.Guid();
    _userQuerier.Setup(x => x.FindIdAsync(user.UniqueName, _cancellationToken)).ReturnsAsync((Guid?)null);
    _userQuerier.Setup(x => x.FindIdsAsync(It.Is<IEmail>(email => email.Address == "ada@example.com"), _cancellationToken)).ReturnsAsync([conflictId]);

    EmailAddressAlreadyUsedException exception = await Assert.ThrowsAsync<EmailAddressAlreadyUsedException>(
      () => _manager.EnsureUniqueAsync(user, _cancellationToken));

    Assert.Equal("The specified email address is already used.", exception.Message);
    Assert.Equal(realm.Id, exception.Data["RealmId"]);
    Assert.Equal(user.Id, exception.Data["UserId"]);
    Assert.Equal(new[] { conflictId }, Assert.IsType<Guid[]>(exception.Data["ConflictIds"]));
    Assert.Equal("ada@example.com", exception.Data["AttemptedValue"]);
    Assert.Equal(nameof(User.EmailAddress), exception.Data["PropertyName"]);
  }

  [Fact(DisplayName = "EnsureUniqueAsync: it should not query the email when a unique email is not required.")]
  public async Task Given_UniqueEmailNotRequired_When_EnsureUniqueAsync_Then_EmailNotQueried()
  {
    User user = new UserBuilder().WithUniqueName("admin").WithEmail(new EmailPayload("ada@example.com")).Build();

    await _manager.EnsureUniqueAsync(user, _cancellationToken);

    _userQuerier.Verify(x => x.FindIdsAsync(It.IsAny<IEmail>(), It.IsAny<CancellationToken>()), Times.Never);
  }

  private string UniqueName() => _faker.Internet.UserName().Replace(" ", string.Empty);
}
