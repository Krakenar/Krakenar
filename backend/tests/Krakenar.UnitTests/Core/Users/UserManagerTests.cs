using Bogus;
using Krakenar.Builders;
using Krakenar.Contracts;
using Krakenar.Contracts.Contacts;
using Krakenar.Core.Passwords;
using Krakenar.Core.Realms;
using Moq;

namespace Krakenar.Core.Users;

[Trait(Traits.Category, Categories.Unit)]
public class UserManagerTests
{
  private readonly CancellationToken _cancellationToken = default;
  private readonly Faker _faker = new();

  private readonly Mock<IApplicationContext> _applicationContext = new();
  private readonly Mock<IPasswordManager> _passwordManager = new();
  private readonly Mock<IUserQuerier> _userQuerier = new();
  private readonly Mock<IUserRepository> _userRepository = new();
  private readonly UserManager _manager;

  public UserManagerTests()
  {
    _manager = new UserManager(
      _applicationContext.Object,
      _passwordManager.Object,
      _userQuerier.Object,
      _userRepository.Object);
    _applicationContext.SetupGet(x => x.RequireUniqueEmail).Returns(false);
    _applicationContext.SetupGet(x => x.RequireConfirmedAccount).Returns(false);
    _applicationContext.SetupGet(x => x.Realm).Returns((Realm?)null);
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

  [Fact(DisplayName = "ResolveAsync: it should resolve by unique name when ids are not included.")]
  public async Task Given_UniqueName_When_ResolveAsync_Then_User()
  {
    UserAggregate user = new(UserId.NewId(realmId: null), TestValues.UniqueName("admin"));
    _userRepository.Setup(x => x.LoadAsync("admin", _cancellationToken)).ReturnsAsync(user);

    UserAggregate? result = await _manager.ResolveAsync("admin", _cancellationToken);

    Assert.Same(user, result);
    _userRepository.Verify(x => x.LoadAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact(DisplayName = "ResolveAsync: it should resolve by id when includeIds is true.")]
  public async Task Given_GuidAndIncludeIds_When_ResolveAsync_Then_User()
  {
    UserAggregate user = new(UserId.NewId(realmId: null), TestValues.UniqueName("admin"));
    _userRepository.Setup(x => x.LoadAsync(user.Id, _cancellationToken)).ReturnsAsync(user);

    UserAggregate? result = await _manager.ResolveAsync(user.EntityId.ToString(), includeIds: true, _cancellationToken);

    Assert.Same(user, result);
  }

  [Fact(DisplayName = "ResolveAsync: it should fall back to unique name when the guid id is not found.")]
  public async Task Given_MissingGuid_When_ResolveAsync_Then_UniqueNameTried()
  {
    Guid id = _faker.Random.Guid();
    string value = id.ToString();
    UserAggregate user = new(UserId.NewId(realmId: null), TestValues.UniqueName(value));
    _userRepository.Setup(x => x.LoadAsync(new UserId(realmId: null, id), _cancellationToken)).ReturnsAsync((UserAggregate?)null);
    _userRepository.Setup(x => x.LoadAsync(value, _cancellationToken)).ReturnsAsync(user);

    UserAggregate? result = await _manager.ResolveAsync(value, includeIds: true, _cancellationToken);

    Assert.Same(user, result);
  }

  [Fact(DisplayName = "ResolveAsync: it should resolve by email when a unique email is required and exactly one user matches.")]
  public async Task Given_UniqueEmail_When_ResolveAsync_Then_User()
  {
    _applicationContext.SetupGet(x => x.RequireUniqueEmail).Returns(true);
    UserAggregate user = new(UserId.NewId(realmId: null), TestValues.UniqueName("admin"));
    _userRepository.Setup(x => x.LoadAsync("ada@example.com", _cancellationToken)).ReturnsAsync((UserAggregate?)null);
    _userRepository.Setup(x => x.LoadAsync(It.Is<IEmail>(email => email.Address == "ada@example.com"), _cancellationToken))
      .ReturnsAsync([user]);

    UserAggregate? result = await _manager.ResolveAsync("ada@example.com", _cancellationToken);

    Assert.Same(user, result);
  }

  [Fact(DisplayName = "ResolveAsync: it should not resolve by email when multiple users match.")]
  public async Task Given_MultipleEmails_When_ResolveAsync_Then_Null()
  {
    _applicationContext.SetupGet(x => x.RequireUniqueEmail).Returns(true);
    UserAggregate first = new(UserId.NewId(realmId: null), TestValues.UniqueName("one"));
    UserAggregate second = new(UserId.NewId(realmId: null), TestValues.UniqueName("two"));
    _userRepository.Setup(x => x.LoadAsync("shared@example.com", _cancellationToken)).ReturnsAsync((UserAggregate?)null);
    _userRepository.Setup(x => x.LoadAsync(It.IsAny<IEmail>(), _cancellationToken)).ReturnsAsync([first, second]);

    Assert.Null(await _manager.ResolveAsync("shared@example.com", _cancellationToken));
  }

  [Fact(DisplayName = "ResolveAsync: it should resolve a custom identifier when includeIds is true.")]
  public async Task Given_CustomIdentifier_When_ResolveAsync_Then_User()
  {
    UserAggregate user = new(UserId.NewId(realmId: null), TestValues.UniqueName("admin"));
    _userRepository.Setup(x => x.LoadAsync("Google:123", _cancellationToken)).ReturnsAsync((UserAggregate?)null);
    _userRepository.Setup(x => x.LoadAsync(It.Is<CustomIdentifierDto>(identifier => identifier.Key == "Google" && identifier.Value == "123"), _cancellationToken))
      .ReturnsAsync(user);

    UserAggregate? result = await _manager.ResolveAsync("Google:123", includeIds: true, _cancellationToken);

    Assert.Same(user, result);
  }

  [Fact(DisplayName = "ResolveAsync: it should return null when nothing matches.")]
  public async Task Given_Unknown_When_ResolveAsync_Then_Null()
  {
    _userRepository.Setup(x => x.LoadAsync(It.IsAny<string>(), _cancellationToken)).ReturnsAsync((UserAggregate?)null);

    Assert.Null(await _manager.ResolveAsync("missing", _cancellationToken));
  }

  private string UniqueName() => _faker.Internet.UserName().Replace(" ", string.Empty);
}
