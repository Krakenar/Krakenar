using Krakenar.Builders;
using Krakenar.Contracts;
using Krakenar.Contracts.Contacts;
using Krakenar.Core.Passwords;
using Moq;

namespace Krakenar.Core.Users;

[Trait(Traits.Category, Categories.Unit)]
public class UserManagerTests
{
  private readonly CancellationToken _cancellationToken;

  private readonly Mock<IApplicationContext> _applicationContext = new();
  private readonly Mock<IPasswordManager> _passwordManager = new();
  private readonly Mock<IUserQuerier> _userQuerier = new();
  private readonly Mock<IUserRepository> _userRepository = new();

  private readonly UserManager _manager;

  public UserManagerTests()
  {
    _cancellationToken = default;
    _manager = new UserManager(
      _applicationContext.Object,
      _passwordManager.Object,
      _userQuerier.Object,
      _userRepository.Object);
  }

  [Fact(DisplayName = "SaveAsync: it should throw UniqueNameAlreadyUsedException when another user uses the unique name.")]
  public async Task Given_UniqueNameConflict_When_SaveAsync_Then_UniqueNameAlreadyUsedException()
  {
    User user = new UserBuilder().WithUniqueName("ada").Build();
    UserId conflictId = UserId.NewId(realmId: null);
    _userQuerier.Setup(x => x.FindIdAsync("ada", _cancellationToken)).ReturnsAsync(conflictId);

    await Assert.ThrowsAsync<UniqueNameAlreadyUsedException>(() => _manager.SaveAsync(user, _cancellationToken));

    _userRepository.Verify(x => x.SaveAsync(It.IsAny<User>(), It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact(DisplayName = "SaveAsync: it should throw EmailAddressAlreadyUsedException when unique email is required and another user uses it.")]
  public async Task Given_EmailConflict_When_SaveAsync_Then_EmailAddressAlreadyUsedException()
  {
    _applicationContext.SetupGet(x => x.RequireUniqueEmail).Returns(true);
    User user = new UserBuilder().WithUniqueName("ada").WithEmail(new EmailPayload("ada@example.com")).Build();
    _userQuerier.Setup(x => x.FindIdAsync("ada", _cancellationToken)).ReturnsAsync((UserId?)null);
    _userQuerier.Setup(x => x.FindIdsAsync(It.Is<IEmail>(e => e.Address == "ada@example.com"), _cancellationToken))
      .ReturnsAsync([UserId.NewId(realmId: null)]);

    await Assert.ThrowsAsync<EmailAddressAlreadyUsedException>(() => _manager.SaveAsync(user, _cancellationToken));
  }

  [Fact(DisplayName = "SaveAsync: it should throw CustomIdentifierAlreadyUsedException when another user uses the identifier.")]
  public async Task Given_IdentifierConflict_When_SaveAsync_Then_CustomIdentifierAlreadyUsedException()
  {
    User user = new UserBuilder().WithUniqueName("ada").Build();
    user.SetIdentifier(new Identifier("Google"), new CustomIdentifierValue("123"));
    _userQuerier.Setup(x => x.FindIdAsync("ada", _cancellationToken)).ReturnsAsync((UserId?)null);
    _userQuerier.Setup(x => x.FindIdAsync(It.Is<CustomIdentifierDto>(i => i.Key == "Google" && i.Value == "123"), _cancellationToken))
      .ReturnsAsync(UserId.NewId(realmId: null));

    await Assert.ThrowsAsync<CustomIdentifierAlreadyUsedException>(() => _manager.SaveAsync(user, _cancellationToken));
  }

  [Fact(DisplayName = "SaveAsync: it should save the user when there are no conflicts.")]
  public async Task Given_NoConflict_When_SaveAsync_Then_Saved()
  {
    User user = new UserBuilder().WithUniqueName("ada").Build();
    _userQuerier.Setup(x => x.FindIdAsync("ada", _cancellationToken)).ReturnsAsync((UserId?)null);

    await _manager.SaveAsync(user, _cancellationToken);

    _userRepository.Verify(x => x.SaveAsync(user, _cancellationToken), Times.Once);
  }

  [Fact(DisplayName = "ResolveAsync: it should resolve by unique name when ids are not included.")]
  public async Task Given_UniqueName_When_ResolveAsync_Then_User()
  {
    User user = new UserBuilder().WithUniqueName("admin").Build();
    _userRepository.Setup(x => x.LoadAsync("admin", _cancellationToken)).ReturnsAsync(user);

    User? result = await _manager.ResolveAsync("admin", _cancellationToken);

    Assert.Same(user, result);
  }

  [Fact(DisplayName = "ResolveAsync: it should resolve by id when includeIds is true.")]
  public async Task Given_GuidAndIncludeIds_When_ResolveAsync_Then_User()
  {
    User user = new UserBuilder().WithUniqueName("admin").Build();
    _userRepository.Setup(x => x.LoadAsync(user.Id, _cancellationToken)).ReturnsAsync(user);

    User? result = await _manager.ResolveAsync(user.EntityId.ToString(), includeIds: true, _cancellationToken);

    Assert.Same(user, result);
  }

  [Fact(DisplayName = "ResolveAsync: it should return null when nothing matches.")]
  public async Task Given_Unknown_When_ResolveAsync_Then_Null()
  {
    _userRepository.Setup(x => x.LoadAsync(It.IsAny<string>(), _cancellationToken)).ReturnsAsync((User?)null);

    Assert.Null(await _manager.ResolveAsync("missing", _cancellationToken));
  }
}
