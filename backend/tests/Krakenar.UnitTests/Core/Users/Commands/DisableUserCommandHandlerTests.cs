using Bogus;
using Krakenar.Builders;
using Krakenar.Contracts.Users;
using Krakenar.Core.Actors;
using Krakenar.Core.Permissions;
using Krakenar.Core.Realms;
using Moq;

namespace Krakenar.Core.Users.Commands;

[Trait(Traits.Category, Categories.Unit)]
public class DisableUserCommandHandlerTests
{
  private readonly CancellationToken _cancellationToken = default;
  private readonly Faker _faker = new();

  private readonly Mock<IApplicationContext> _applicationContext = new();
  private readonly Mock<IPermissionService> _permissionService = new();
  private readonly Mock<IUserQuerier> _userQuerier = new();
  private readonly Mock<IUserRepository> _userRepository = new();

  private readonly DisableUserCommandHandler _handler;
  private readonly ActingParty _party;

  public DisableUserCommandHandlerTests()
  {
    _handler = new DisableUserCommandHandler(
      _applicationContext.Object,
      _permissionService.Object,
      _userQuerier.Object,
      _userRepository.Object);

    _party = new ActingPartyBuilder().WithPrincipal(new ActorDtoBuilder().AsSystem().Build()).Build();
    _applicationContext.SetupGet(x => x.Party).Returns(_party);
    _applicationContext.SetupGet(x => x.Realm).Returns((Realm?)null);
    _applicationContext.Setup(x => x.SaveChangesAsync(_cancellationToken)).ReturnsAsync(1);
    _permissionService.Setup(x => x.CheckAsync(Actions.Disable, It.IsAny<User>(), _cancellationToken)).Returns(Task.CompletedTask);
    _userRepository.Setup(x => x.LoadAsync(It.IsAny<Guid>(), _cancellationToken)).ReturnsAsync((User?)null);
  }

  [Fact(DisplayName = "It should disable the user.")]
  public async Task Given_User_When_HandleAsync_Then_Disabled()
  {
    User user = new UserBuilder().WithUniqueName(_faker.Internet.UserName()).WithParty(_party).Build();
    _userRepository.Setup(x => x.LoadAsync(user.Id, _cancellationToken)).ReturnsAsync(user);
    UserDto dto = new()
    {
      Id = user.Id,
      UniqueName = user.UniqueName,
      IsDisabled = true
    };
    _userQuerier.Setup(x => x.ReadAsync(user, _cancellationToken)).ReturnsAsync(dto);

    UserDto result = await _handler.HandleAsync(new DisableUserCommand(user.Id), _cancellationToken);

    Assert.Same(dto, result);
    Assert.True(user.IsDisabled);
    Assert.Equal(_party.Principal.GetActorId(), user.DisabledBy);
    Assert.NotNull(user.DisabledOn);
    _permissionService.Verify(x => x.CheckAsync(Actions.Disable, user, _cancellationToken), Times.Once);
    _userRepository.Verify(x => x.Update(user), Times.Once);
    _applicationContext.Verify(x => x.SaveChangesAsync(_cancellationToken), Times.Once);
    _userQuerier.Verify(x => x.ReadAsync(user, _cancellationToken), Times.Once);
  }

  [Fact(DisplayName = "It should save a user that is already disabled.")]
  public async Task Given_AlreadyDisabled_When_HandleAsync_Then_Saved()
  {
    User user = new UserBuilder().WithUniqueName("admin").Build();
    DateTime disabledOn = new(2026, 1, 2, 3, 4, 5, DateTimeKind.Utc);
    user.Disable(disabledOn, _party);
    _userRepository.Setup(x => x.LoadAsync(user.Id, _cancellationToken)).ReturnsAsync(user);
    _userQuerier.Setup(x => x.ReadAsync(user, _cancellationToken)).ReturnsAsync(new UserDto { Id = user.Id, IsDisabled = true });

    Assert.NotNull(await _handler.HandleAsync(new DisableUserCommand(user.Id), _cancellationToken));

    Assert.True(user.IsDisabled);
    Assert.Equal(disabledOn, user.DisabledOn);
    _userRepository.Verify(x => x.Update(user), Times.Once);
    _applicationContext.Verify(x => x.SaveChangesAsync(_cancellationToken), Times.Once);
  }

  [Fact(DisplayName = "It should throw EntityNotFoundException when the user was not found.")]
  public async Task Given_NotFound_When_HandleAsync_Then_EntityNotFoundException()
  {
    Realm realm = new RealmBuilder().WithId(_faker.Random.Guid()).Build();
    _applicationContext.SetupGet(x => x.Realm).Returns(realm);
    Guid id = _faker.Random.Guid();

    var exception = await Assert.ThrowsAsync<EntityNotFoundException>(() => _handler.HandleAsync(new DisableUserCommand(id), _cancellationToken));

    Assert.Equal(realm.Id, exception.Data["RealmId"]);
    Assert.Equal(User.EntityType, exception.Data["EntityType"]);
    Assert.Equal(id.ToString(), exception.Data["AttemptedValue"]);
    Assert.Equal("Id", exception.Data["PropertyName"]);
    _permissionService.Verify(x => x.CheckAsync(It.IsAny<string>(), It.IsAny<object?>(), It.IsAny<CancellationToken>()), Times.Never);
    _userRepository.Verify(x => x.Update(It.IsAny<User>()), Times.Never);
    _applicationContext.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact(DisplayName = "It should not disable the user when the permission is denied.")]
  public async Task Given_PermissionDenied_When_HandleAsync_Then_NotDisabled()
  {
    User user = new UserBuilder().WithUniqueName("admin").Build();
    _userRepository.Setup(x => x.LoadAsync(user.Id, _cancellationToken)).ReturnsAsync(user);
    _permissionService.Setup(x => x.CheckAsync(Actions.Disable, user, _cancellationToken))
      .ThrowsAsync(new PermissionDeniedException(_party, Actions.Disable, user.GetEntityId(), realmId: null));

    await Assert.ThrowsAsync<PermissionDeniedException>(() => _handler.HandleAsync(new DisableUserCommand(user.Id), _cancellationToken));

    Assert.False(user.IsDisabled);
    Assert.Null(user.DisabledOn);
    _userRepository.Verify(x => x.Update(It.IsAny<User>()), Times.Never);
    _applicationContext.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
  }
}
