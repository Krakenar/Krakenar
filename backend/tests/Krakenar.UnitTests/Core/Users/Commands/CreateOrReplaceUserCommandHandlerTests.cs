using Bogus;
using Krakenar.Builders;
using Krakenar.Contracts.Users;
using Krakenar.Core.Passwords;
using Krakenar.Core.Permissions;
using Krakenar.Core.Settings;
using Moq;

namespace Krakenar.Core.Users.Commands;

[Trait(Traits.Category, Categories.Unit)]
public class CreateOrReplaceUserCommandHandlerTests
{
  private readonly CancellationToken _cancellationToken;
  private readonly Faker _faker = new();

  private readonly Mock<IApplicationContext> _applicationContext = new();
  private readonly Mock<IPasswordManager> _passwordManager = new();
  private readonly Mock<IPermissionService> _permissionService = new();
  private readonly Mock<IUserManager> _userManager = new();
  private readonly Mock<IUserQuerier> _userQuerier = new();
  private readonly Mock<IUserRepository> _userRepository = new();

  private readonly CreateOrReplaceUserCommandHandler _handler;

  public CreateOrReplaceUserCommandHandlerTests()
  {
    _cancellationToken = default;
    _handler = new CreateOrReplaceUserCommandHandler(
      _applicationContext.Object,
      _permissionService.Object,
      _userManager.Object,
      _userQuerier.Object,
      _userRepository.Object);

    _applicationContext.SetupGet(x => x.UniqueNameSettings).Returns(new UniqueNameSettings());
    _applicationContext.SetupGet(x => x.PasswordSettings).Returns(new PasswordSettings());
    _permissionService.Setup(x => x.CheckAsync(It.IsAny<string>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
    _permissionService.Setup(x => x.CheckAsync(It.IsAny<string>(), It.IsAny<object?>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
    _userManager.Setup(x => x.SaveAsync(It.IsAny<User>(), _cancellationToken)).Returns(Task.CompletedTask);
    _userRepository.Setup(x => x.LoadAsync(It.IsAny<UserId>(), _cancellationToken)).ReturnsAsync((User?)null);
  }

  [Fact(DisplayName = "It should create a new user when no ID is provided.")]
  public async Task Given_NoId_When_HandleAsync_Then_Created()
  {
    CreateOrReplaceUserPayload payload = new("ada")
    {
      FirstName = "Ada",
      LastName = "Lovelace"
    };
    UserDto dto = new() { UniqueName = "ada" };
    _userQuerier.Setup(x => x.ReadAsync(It.IsAny<User>(), _cancellationToken)).ReturnsAsync(dto);

    CreateOrReplaceUserResult result = await _handler.HandleAsync(new CreateOrReplaceUserCommand(payload, Id: null), _cancellationToken);

    Assert.True(result.Created);
    Assert.Same(dto, result.User);
    _permissionService.Verify(x => x.CheckAsync(Actions.CreateUser, _cancellationToken), Times.Once);
    _userManager.Verify(x => x.SaveAsync(It.Is<User>(u => u.UniqueName.Value == "ada" && u.FirstName!.Value == "Ada"), _cancellationToken), Times.Once);
  }

  [Fact(DisplayName = "It should replace an existing user when found by ID.")]
  public async Task Given_ExistingUser_When_HandleAsync_Then_Replaced()
  {
    Guid id = _faker.Random.Guid();
    User user = new UserBuilder().WithId(id).WithUniqueName("old-name").Build();
    _userRepository.Setup(x => x.LoadAsync(user.Id, _cancellationToken)).ReturnsAsync(user);

    CreateOrReplaceUserPayload payload = new("new-name")
    {
      FirstName = "Grace"
    };
    UserDto dto = new() { Id = id, UniqueName = "new-name" };
    _userQuerier.Setup(x => x.ReadAsync(user, _cancellationToken)).ReturnsAsync(dto);

    CreateOrReplaceUserResult result = await _handler.HandleAsync(new CreateOrReplaceUserCommand(payload, id), _cancellationToken);

    Assert.False(result.Created);
    Assert.Same(dto, result.User);
    Assert.Equal("new-name", user.UniqueName.Value);
    Assert.Equal("Grace", user.FirstName?.Value);
    _permissionService.Verify(x => x.CheckAsync(Actions.Update, user, _cancellationToken), Times.Once);
    _userManager.Verify(x => x.SaveAsync(user, _cancellationToken), Times.Once);
  }

  [Fact(DisplayName = "It should throw ValidationException when the payload is invalid.")]
  public async Task Given_InvalidPayload_When_HandleAsync_Then_ValidationException()
  {
    await Assert.ThrowsAsync<FluentValidation.ValidationException>(
      () => _handler.HandleAsync(new CreateOrReplaceUserCommand(new CreateOrReplaceUserPayload(string.Empty), Id: null), _cancellationToken));

    _userManager.Verify(x => x.SaveAsync(It.IsAny<User>(), It.IsAny<CancellationToken>()), Times.Never);
  }
}
