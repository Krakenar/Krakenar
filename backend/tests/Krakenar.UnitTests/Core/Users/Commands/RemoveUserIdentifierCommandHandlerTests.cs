using Bogus;
using Krakenar.Builders;
using Krakenar.Contracts.Users;
using Krakenar.Core.Actors;
using Krakenar.Core.Permissions;
using Krakenar.Core.Realms;
using Krakenar.Core.Users.Events;
using Moq;

namespace Krakenar.Core.Users.Commands;

[Trait(Traits.Category, Categories.Unit)]
public class RemoveUserIdentifierCommandHandlerTests
{
  private readonly CancellationToken _cancellationToken = default;
  private readonly Faker _faker = new();

  private readonly Mock<IApplicationContext> _applicationContext = new();
  private readonly Mock<IPermissionService> _permissionService = new();
  private readonly Mock<IUserQuerier> _userQuerier = new();
  private readonly Mock<IUserRepository> _userRepository = new();

  private readonly RemoveUserIdentifierCommandHandler _handler;
  private readonly ActingParty _party;

  public RemoveUserIdentifierCommandHandlerTests()
  {
    _handler = new RemoveUserIdentifierCommandHandler(
      _applicationContext.Object,
      _permissionService.Object,
      _userQuerier.Object,
      _userRepository.Object);

    _party = new ActingPartyBuilder().WithPrincipal(new ActorDtoBuilder().AsSystem().Build()).Build();
    _applicationContext.SetupGet(x => x.Party).Returns(_party);
    _applicationContext.SetupGet(x => x.Realm).Returns((Realm?)null);
    _applicationContext.Setup(x => x.SaveChangesAsync(_cancellationToken)).ReturnsAsync(1);
    _permissionService.Setup(x => x.CheckAsync(Actions.RemoveIdentifier, It.IsAny<User>(), _cancellationToken)).Returns(Task.CompletedTask);
    _userRepository.Setup(x => x.LoadAsync(It.IsAny<Guid>(), _cancellationToken)).ReturnsAsync((User?)null);
  }

  [Fact(DisplayName = "It should remove the identifier.")]
  public async Task Given_Identifier_When_HandleAsync_Then_Removed()
  {
    User user = new UserBuilder().WithUniqueName(_faker.Internet.UserName()).WithParty(_party).Build();
    user.SetIdentifier(TestValues.CustomIdentifier("Google", "123"));
    user.ClearChanges();
    _userRepository.Setup(x => x.LoadAsync(user.Id, _cancellationToken)).ReturnsAsync(user);
    UserDto dto = new()
    {
      Id = user.Id,
      UniqueName = user.UniqueName
    };
    _userQuerier.Setup(x => x.ReadAsync(user, _cancellationToken)).ReturnsAsync(dto);

    UserDto result = await _handler.HandleAsync(new RemoveUserIdentifierCommand(user.Id, "Google"), _cancellationToken);

    Assert.Same(dto, result);
    Assert.Empty(user.CustomIdentifiers);
    UserIdentifierChanged changed = Assert.IsType<UserIdentifierChanged>(Assert.Single(user.Changes));
    Assert.Equal("Google", changed.Key);
    Assert.Equal("123", changed.Value.Old);
    Assert.Null(changed.Value.New);
    _permissionService.Verify(x => x.CheckAsync(Actions.RemoveIdentifier, user, _cancellationToken), Times.Once);
    _userRepository.Verify(x => x.Update(user), Times.Once);
    _applicationContext.Verify(x => x.SaveChangesAsync(_cancellationToken), Times.Once);
  }

  [Fact(DisplayName = "It should throw EntityNotFoundException when the user was not found.")]
  public async Task Given_NotFound_When_HandleAsync_Then_EntityNotFoundException()
  {
    Realm realm = new RealmBuilder().WithId(_faker.Random.Guid()).Build();
    _applicationContext.SetupGet(x => x.Realm).Returns(realm);
    Guid id = _faker.Random.Guid();

    EntityNotFoundException exception = await Assert.ThrowsAsync<EntityNotFoundException>(
      () => _handler.HandleAsync(new RemoveUserIdentifierCommand(id, "Google"), _cancellationToken));

    Assert.Equal(realm.Id, exception.Data["RealmId"]);
    Assert.Equal(User.EntityType, exception.Data["EntityType"]);
    Assert.Equal(id.ToString(), exception.Data["AttemptedValue"]);
    Assert.Equal("Id", exception.Data["PropertyName"]);
    _permissionService.Verify(x => x.CheckAsync(It.IsAny<string>(), It.IsAny<object?>(), It.IsAny<CancellationToken>()), Times.Never);
    _userRepository.Verify(x => x.Update(It.IsAny<User>()), Times.Never);
  }

  [Fact(DisplayName = "It should throw ValidationException when the key is not a valid identifier.")]
  public async Task Given_InvalidKey_When_HandleAsync_Then_ValidationException()
  {
    User user = new UserBuilder().WithUniqueName(_faker.Internet.UserName()).Build();
    _userRepository.Setup(x => x.LoadAsync(user.Id, _cancellationToken)).ReturnsAsync(user);

    FluentValidation.ValidationException exception = await Assert.ThrowsAsync<FluentValidation.ValidationException>(
      () => _handler.HandleAsync(new RemoveUserIdentifierCommand(user.Id, "123_invalid"), _cancellationToken));

    Assert.Contains(exception.Errors, error => error.ErrorCode == "IdentifierValidator" && error.PropertyName == "Value");
    _userRepository.Verify(x => x.LoadAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
    _userRepository.Verify(x => x.Update(It.IsAny<User>()), Times.Never);
    _applicationContext.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact(DisplayName = "It should not remove the identifier when the permission is denied.")]
  public async Task Given_PermissionDenied_When_HandleAsync_Then_NotRemoved()
  {
    User user = new UserBuilder().WithUniqueName(_faker.Internet.UserName()).WithParty(_party).Build();
    user.SetIdentifier(TestValues.CustomIdentifier("Google", "123"));
    _userRepository.Setup(x => x.LoadAsync(user.Id, _cancellationToken)).ReturnsAsync(user);
    _permissionService.Setup(x => x.CheckAsync(Actions.RemoveIdentifier, user, _cancellationToken))
      .ThrowsAsync(new PermissionDeniedException(_party, Actions.RemoveIdentifier, user.GetEntityId(), realmId: null));

    await Assert.ThrowsAsync<PermissionDeniedException>(
      () => _handler.HandleAsync(new RemoveUserIdentifierCommand(user.Id, "Google"), _cancellationToken));

    Assert.Equal("Google", Assert.Single(user.CustomIdentifiers).Key);
    _userRepository.Verify(x => x.Update(It.IsAny<User>()), Times.Never);
    _applicationContext.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
  }
}
