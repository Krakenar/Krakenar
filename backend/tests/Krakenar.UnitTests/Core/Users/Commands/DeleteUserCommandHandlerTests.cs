using Bogus;
using Krakenar.Builders;
using Krakenar.Contracts.Users;
using Krakenar.Core.Actors;
using Krakenar.Core.Permissions;
using Krakenar.Core.Realms;
using Moq;

namespace Krakenar.Core.Users.Commands;

[Trait(Traits.Category, Categories.Unit)]
public class DeleteUserCommandHandlerTests
{
  private readonly CancellationToken _cancellationToken = default;
  private readonly Faker _faker = new();

  private readonly Mock<IApplicationContext> _applicationContext = new();
  private readonly Mock<IPermissionService> _permissionService = new();
  private readonly Mock<IUserQuerier> _userQuerier = new();
  private readonly Mock<IUserRepository> _userRepository = new();

  private readonly DeleteUserCommandHandler _handler;
  private readonly ActingParty _party;

  public DeleteUserCommandHandlerTests()
  {
    _handler = new DeleteUserCommandHandler(
      _applicationContext.Object,
      _permissionService.Object,
      _userQuerier.Object,
      _userRepository.Object);

    _party = new ActingPartyBuilder().WithPrincipal(new ActorDtoBuilder().AsSystem().Build()).Build();
    _applicationContext.SetupGet(x => x.Party).Returns(_party);
    _applicationContext.SetupGet(x => x.Realm).Returns((Realm?)null);
    _applicationContext.Setup(x => x.SaveChangesAsync(_cancellationToken)).ReturnsAsync(1);
    _permissionService.Setup(x => x.CheckAsync(Actions.Delete, It.IsAny<User>(), _cancellationToken)).Returns(Task.CompletedTask);
    _userRepository.Setup(x => x.LoadAsync(It.IsAny<Guid>(), _cancellationToken)).ReturnsAsync((User?)null);
  }

  [Fact(DisplayName = "It should delete the user.")]
  public async Task Given_User_When_HandleAsync_Then_Deleted()
  {
    User user = new UserBuilder().WithUniqueName(_faker.Internet.UserName()).WithParty(_party).Build();
    _userRepository.Setup(x => x.LoadAsync(user.Id, _cancellationToken)).ReturnsAsync(user);
    UserDto dto = new()
    {
      Id = user.Id,
      UniqueName = user.UniqueName
    };
    _userQuerier.Setup(x => x.ReadAsync(user, _cancellationToken)).ReturnsAsync(dto);

    UserDto? result = await _handler.HandleAsync(new DeleteUserCommand(user.Id), _cancellationToken);

    Assert.Same(dto, result);
    _permissionService.Verify(x => x.CheckAsync(Actions.Delete, user, _cancellationToken), Times.Once);
    _userQuerier.Verify(x => x.ReadAsync(user, _cancellationToken), Times.Once);
    _userRepository.Verify(x => x.Remove(user), Times.Once);
    _applicationContext.Verify(x => x.SaveChangesAsync(_cancellationToken), Times.Once);
  }

  [Fact(DisplayName = "It should throw EntityNotFoundException when the user was not found.")]
  public async Task Given_NotFound_When_HandleAsync_Then_EntityNotFoundException()
  {
    Realm realm = new RealmBuilder().WithId(_faker.Random.Guid()).Build();
    _applicationContext.SetupGet(x => x.Realm).Returns(realm);
    Guid id = _faker.Random.Guid();

    var exception = await Assert.ThrowsAsync<EntityNotFoundException>(() => _handler.HandleAsync(new DeleteUserCommand(id), _cancellationToken));

    Assert.Equal(realm.Id, exception.Data["RealmId"]);
    Assert.Equal(User.EntityType, exception.Data["EntityType"]);
    Assert.Equal(id.ToString(), exception.Data["AttemptedValue"]);
    Assert.Equal("Id", exception.Data["PropertyName"]);
    _userRepository.Verify(x => x.LoadAsync(id, _cancellationToken), Times.Once);
    _permissionService.Verify(x => x.CheckAsync(It.IsAny<string>(), It.IsAny<object?>(), It.IsAny<CancellationToken>()), Times.Never);
    _userRepository.Verify(x => x.Remove(It.IsAny<User>()), Times.Never);
    _applicationContext.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact(DisplayName = "It should not remove the user when the permission is denied.")]
  public async Task Given_PermissionDenied_When_HandleAsync_Then_NotRemoved()
  {
    User user = new UserBuilder().WithUniqueName("admin").Build();
    _userRepository.Setup(x => x.LoadAsync(user.Id, _cancellationToken)).ReturnsAsync(user);
    _permissionService.Setup(x => x.CheckAsync(Actions.Delete, user, _cancellationToken))
      .ThrowsAsync(new PermissionDeniedException(_party, Actions.Delete, user.GetEntityId(), realmId: null));

    await Assert.ThrowsAsync<PermissionDeniedException>(() => _handler.HandleAsync(new DeleteUserCommand(user.Id), _cancellationToken));

    _userQuerier.Verify(x => x.ReadAsync(It.IsAny<User>(), It.IsAny<CancellationToken>()), Times.Never);
    _userRepository.Verify(x => x.Remove(It.IsAny<User>()), Times.Never);
    _applicationContext.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
  }
}
