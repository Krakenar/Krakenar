using Bogus;
using Krakenar.Builders;
using Krakenar.Contracts.Users;
using Krakenar.Core.Passwords;
using Krakenar.Core.Permissions;
using Krakenar.Core.Sessions;
using Moq;

namespace Krakenar.Core.Users.Commands;

[Trait(Traits.Category, Categories.Unit)]
public class DeleteUserCommandHandlerTests
{
  private readonly CancellationToken _cancellationToken;
  private readonly Faker _faker = new();

  private readonly Mock<IApplicationContext> _applicationContext = new();
  private readonly Mock<IOneTimePasswordRepository> _oneTimePasswordRepository = new();
  private readonly Mock<IPermissionService> _permissionService = new();
  private readonly Mock<ISessionRepository> _sessionRepository = new();
  private readonly Mock<IUserQuerier> _userQuerier = new();
  private readonly Mock<IUserRepository> _userRepository = new();

  private readonly DeleteUserCommandHandler _handler;

  public DeleteUserCommandHandlerTests()
  {
    _cancellationToken = default;
    _handler = new DeleteUserCommandHandler(
      _applicationContext.Object,
      _oneTimePasswordRepository.Object,
      _permissionService.Object,
      _sessionRepository.Object,
      _userQuerier.Object,
      _userRepository.Object);

    _oneTimePasswordRepository.Setup(x => x.LoadAsync(It.IsAny<UserId>(), _cancellationToken)).ReturnsAsync([]);
    _permissionService.Setup(x => x.CheckAsync(It.IsAny<string>(), It.IsAny<object?>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
    _sessionRepository.Setup(x => x.LoadAsync(It.IsAny<UserId>(), It.IsAny<bool?>(), _cancellationToken)).ReturnsAsync([]);
    _userRepository.Setup(x => x.LoadAsync(It.IsAny<UserId>(), _cancellationToken)).ReturnsAsync((User?)null);
  }

  [Fact(DisplayName = "HandleAsync: it should delete the user, their OTPs and sessions, and return the DTO.")]
  public async Task Given_User_When_HandleAsync_Then_Deleted()
  {
    Guid id = _faker.Random.Guid();
    User user = new UserBuilder().WithId(id).WithUniqueName("ada").Build();
    UserDto dto = new() { Id = id, UniqueName = "ada" };
    _userRepository.Setup(x => x.LoadAsync(user.Id, _cancellationToken)).ReturnsAsync(user);
    _userQuerier.Setup(x => x.ReadAsync(user, _cancellationToken)).ReturnsAsync(dto);

    UserDto result = await _handler.HandleAsync(new DeleteUserCommand(id), _cancellationToken);

    Assert.Same(dto, result);
    Assert.True(user.IsDeleted);
    _permissionService.Verify(x => x.CheckAsync(Actions.Delete, user, _cancellationToken), Times.Once);
    _oneTimePasswordRepository.Verify(x => x.SaveAsync(It.IsAny<IEnumerable<OneTimePassword>>(), _cancellationToken), Times.Once);
    _sessionRepository.Verify(x => x.SaveAsync(It.IsAny<IEnumerable<Session>>(), _cancellationToken), Times.Once);
    _userRepository.Verify(x => x.SaveAsync(user, _cancellationToken), Times.Once);
  }

  [Fact(DisplayName = "HandleAsync: it should throw EntityNotFoundException when the user is not found.")]
  public async Task Given_NotFound_When_HandleAsync_Then_EntityNotFoundException()
  {
    await Assert.ThrowsAsync<EntityNotFoundException>(
      () => _handler.HandleAsync(new DeleteUserCommand(_faker.Random.Guid()), _cancellationToken));

    _userRepository.Verify(x => x.SaveAsync(It.IsAny<User>(), It.IsAny<CancellationToken>()), Times.Never);
  }
}
