using Bogus;
using Krakenar.Builders;
using Krakenar.Contracts;
using Krakenar.Contracts.Users;
using Krakenar.Core.Passwords;
using Krakenar.Core.Permissions;
using Krakenar.Core.Settings;
using Moq;

namespace Krakenar.Core.Users.Commands;

[Trait(Traits.Category, Categories.Unit)]
public class UpdateUserCommandHandlerTests
{
  private readonly CancellationToken _cancellationToken;
  private readonly Faker _faker = new();

  private readonly Mock<IApplicationContext> _applicationContext = new();
  private readonly Mock<IPasswordManager> _passwordManager = new();
  private readonly Mock<IPermissionService> _permissionService = new();
  private readonly Mock<IUserManager> _userManager = new();
  private readonly Mock<IUserQuerier> _userQuerier = new();
  private readonly Mock<IUserRepository> _userRepository = new();

  private readonly UpdateUserCommandHandler _handler;

  public UpdateUserCommandHandlerTests()
  {
    _cancellationToken = default;
    _handler = new UpdateUserCommandHandler(
      _applicationContext.Object,
      _permissionService.Object,
      _userManager.Object,
      _userQuerier.Object,
      _userRepository.Object);

    _applicationContext.SetupGet(x => x.UniqueNameSettings).Returns(new UniqueNameSettings());
    _applicationContext.SetupGet(x => x.PasswordSettings).Returns(new PasswordSettings());
    _permissionService.Setup(x => x.CheckAsync(It.IsAny<string>(), It.IsAny<object?>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
    _userManager.Setup(x => x.SaveAsync(It.IsAny<User>(), _cancellationToken)).Returns(Task.CompletedTask);
    _userRepository.Setup(x => x.LoadAsync(It.IsAny<UserId>(), _cancellationToken)).ReturnsAsync((User?)null);
  }

  [Fact(DisplayName = "It should throw EntityNotFoundException when the user is not found.")]
  public async Task Given_NotFound_When_HandleAsync_Then_EntityNotFoundException()
  {
    await Assert.ThrowsAsync<EntityNotFoundException>(
      () => _handler.HandleAsync(new UpdateUserCommand(_faker.Random.Guid(), new UpdateUserPayload()), _cancellationToken));

    _userManager.Verify(x => x.SaveAsync(It.IsAny<User>(), It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact(DisplayName = "It should update the user and return the DTO.")]
  public async Task Given_User_When_HandleAsync_Then_Updated()
  {
    Guid id = _faker.Random.Guid();
    User user = new UserBuilder().WithId(id).WithUniqueName("ada").Build();
    _userRepository.Setup(x => x.LoadAsync(user.Id, _cancellationToken)).ReturnsAsync(user);

    UpdateUserPayload payload = new()
    {
      UniqueName = "grace",
      FirstName = new Optional<string>("Grace"),
      LastName = new Optional<string>("Hopper")
    };
    UserDto dto = new() { Id = id, UniqueName = "grace" };
    _userQuerier.Setup(x => x.ReadAsync(user, _cancellationToken)).ReturnsAsync(dto);

    UserDto result = await _handler.HandleAsync(new UpdateUserCommand(id, payload), _cancellationToken);

    Assert.Same(dto, result);
    Assert.Equal("grace", user.UniqueName.Value);
    Assert.Equal("Grace", user.FirstName?.Value);
    Assert.Equal("Hopper", user.LastName?.Value);
    _permissionService.Verify(x => x.CheckAsync(Actions.Update, user, _cancellationToken), Times.Once);
    _userManager.Verify(x => x.SaveAsync(user, _cancellationToken), Times.Once);
  }
}
