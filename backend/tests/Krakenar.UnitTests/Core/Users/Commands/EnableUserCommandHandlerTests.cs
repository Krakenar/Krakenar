using Bogus;
using Krakenar.Builders;
using Krakenar.Contracts.Users;
using Krakenar.Core.Permissions;
using Moq;

namespace Krakenar.Core.Users.Commands;

[Trait(Traits.Category, Categories.Unit)]
public class EnableUserCommandHandlerTests
{
  private readonly CancellationToken _cancellationToken;
  private readonly Faker _faker = new();

  private readonly Mock<IApplicationContext> _applicationContext = new();
  private readonly Mock<IPermissionService> _permissionService = new();
  private readonly Mock<IUserQuerier> _userQuerier = new();
  private readonly Mock<IUserRepository> _userRepository = new();

  private readonly EnableUserCommandHandler _handler;

  public EnableUserCommandHandlerTests()
  {
    _cancellationToken = default;
    _handler = new EnableUserCommandHandler(
      _applicationContext.Object,
      _permissionService.Object,
      _userQuerier.Object,
      _userRepository.Object);

    _permissionService.Setup(x => x.CheckAsync(It.IsAny<string>(), It.IsAny<object?>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
    _userRepository.Setup(x => x.LoadAsync(It.IsAny<UserId>(), _cancellationToken)).ReturnsAsync((User?)null);
  }

  [Fact(DisplayName = "It should enable a disabled user and return the DTO.")]
  public async Task Given_DisabledUser_When_HandleAsync_Then_Enabled()
  {
    Guid id = _faker.Random.Guid();
    User user = new UserBuilder().WithId(id).WithUniqueName("ada").Build();
    user.Disable();
    UserDto dto = new() { Id = id, UniqueName = "ada", IsDisabled = false };
    _userRepository.Setup(x => x.LoadAsync(user.Id, _cancellationToken)).ReturnsAsync(user);
    _userQuerier.Setup(x => x.ReadAsync(user, _cancellationToken)).ReturnsAsync(dto);

    UserDto result = await _handler.HandleAsync(new EnableUserCommand(id), _cancellationToken);

    Assert.Same(dto, result);
    Assert.False(user.IsDisabled);
    _permissionService.Verify(x => x.CheckAsync(Actions.Enable, user, _cancellationToken), Times.Once);
    _userRepository.Verify(x => x.SaveAsync(user, _cancellationToken), Times.Once);
  }

  [Fact(DisplayName = "It should throw EntityNotFoundException when the user is not found.")]
  public async Task Given_NotFound_When_HandleAsync_Then_EntityNotFoundException()
  {
    await Assert.ThrowsAsync<EntityNotFoundException>(
      () => _handler.HandleAsync(new EnableUserCommand(_faker.Random.Guid()), _cancellationToken));

    _userRepository.Verify(x => x.SaveAsync(It.IsAny<User>(), It.IsAny<CancellationToken>()), Times.Never);
  }
}
