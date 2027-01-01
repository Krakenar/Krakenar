using Bogus;
using Krakenar.Builders;
using Krakenar.Contracts.Users;
using Krakenar.Core.Permissions;
using Moq;

namespace Krakenar.Core.Users.Commands;

[Trait(Traits.Category, Categories.Unit)]
public class SaveUserIdentifierCommandHandlerTests
{
  private readonly CancellationToken _cancellationToken;
  private readonly Faker _faker = new();

  private readonly Mock<IApplicationContext> _applicationContext = new();
  private readonly Mock<IPermissionService> _permissionService = new();
  private readonly Mock<IUserManager> _userManager = new();
  private readonly Mock<IUserQuerier> _userQuerier = new();
  private readonly Mock<IUserRepository> _userRepository = new();

  private readonly SaveUserIdentifierCommandHandler _handler;

  public SaveUserIdentifierCommandHandlerTests()
  {
    _cancellationToken = default;
    _handler = new SaveUserIdentifierCommandHandler(
      _applicationContext.Object,
      _permissionService.Object,
      _userManager.Object,
      _userQuerier.Object,
      _userRepository.Object);

    _permissionService.Setup(x => x.CheckAsync(It.IsAny<string>(), It.IsAny<object?>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
    _userManager.Setup(x => x.SaveAsync(It.IsAny<User>(), _cancellationToken)).Returns(Task.CompletedTask);
    _userRepository.Setup(x => x.LoadAsync(It.IsAny<UserId>(), _cancellationToken)).ReturnsAsync((User?)null);
  }

  [Fact(DisplayName = "It should save the custom identifier and return the DTO.")]
  public async Task Given_ValidPayload_When_HandleAsync_Then_Saved()
  {
    Guid id = _faker.Random.Guid();
    User user = new UserBuilder().WithId(id).WithUniqueName("ada").Build();
    UserDto dto = new() { Id = id, UniqueName = "ada" };
    _userRepository.Setup(x => x.LoadAsync(user.Id, _cancellationToken)).ReturnsAsync(user);
    _userQuerier.Setup(x => x.ReadAsync(user, _cancellationToken)).ReturnsAsync(dto);

    UserDto result = await _handler.HandleAsync(
      new SaveUserIdentifierCommand(id, "Google", new SaveUserIdentifierPayload("12345")),
      _cancellationToken);

    Assert.Same(dto, result);
    Assert.Equal("12345", user.CustomIdentifiers[new Identifier("Google")].Value);
    _permissionService.Verify(x => x.CheckAsync(Actions.SaveIdentifier, user, _cancellationToken), Times.Once);
    _userManager.Verify(x => x.SaveAsync(user, _cancellationToken), Times.Once);
  }

  [Fact(DisplayName = "It should throw EntityNotFoundException when the user is not found.")]
  public async Task Given_NotFound_When_HandleAsync_Then_EntityNotFoundException()
  {
    await Assert.ThrowsAsync<EntityNotFoundException>(
      () => _handler.HandleAsync(new SaveUserIdentifierCommand(_faker.Random.Guid(), "Google", new SaveUserIdentifierPayload("12345")), _cancellationToken));

    _userManager.Verify(x => x.SaveAsync(It.IsAny<User>(), It.IsAny<CancellationToken>()), Times.Never);
  }
}
