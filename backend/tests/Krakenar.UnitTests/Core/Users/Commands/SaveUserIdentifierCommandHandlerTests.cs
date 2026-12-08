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
public class SaveUserIdentifierCommandHandlerTests
{
  private readonly CancellationToken _cancellationToken = default;
  private readonly Faker _faker = new();

  private readonly Mock<IApplicationContext> _applicationContext = new();
  private readonly Mock<IPermissionService> _permissionService = new();
  private readonly Mock<IUserManager> _userManager = new();
  private readonly Mock<IUserQuerier> _userQuerier = new();
  private readonly Mock<IUserRepository> _userRepository = new();

  private readonly SaveUserIdentifierCommandHandler _handler;
  private readonly ActingParty _party;

  public SaveUserIdentifierCommandHandlerTests()
  {
    _handler = new SaveUserIdentifierCommandHandler(
      _applicationContext.Object,
      _permissionService.Object,
      _userManager.Object,
      _userQuerier.Object,
      _userRepository.Object);

    _party = new ActingPartyBuilder().WithPrincipal(new ActorDtoBuilder().AsSystem().Build()).Build();
    _applicationContext.SetupGet(x => x.Party).Returns(_party);
    _applicationContext.SetupGet(x => x.Realm).Returns((Realm?)null);
    _applicationContext.Setup(x => x.SaveChangesAsync(_cancellationToken)).ReturnsAsync(1);
    _permissionService.Setup(x => x.CheckAsync(Actions.SaveIdentifier, It.IsAny<User>(), _cancellationToken)).Returns(Task.CompletedTask);
    _userManager.Setup(x => x.EnsureUniqueAsync(It.IsAny<User>(), _cancellationToken)).Returns(Task.CompletedTask);
    _userRepository.Setup(x => x.LoadAsync(It.IsAny<Guid>(), _cancellationToken)).ReturnsAsync((User?)null);
  }

  [Fact(DisplayName = "It should save a trimmed identifier.")]
  public async Task Given_User_When_HandleAsync_Then_IdentifierSaved()
  {
    User user = new UserBuilder().WithUniqueName(_faker.Internet.UserName()).WithParty(_party).Build();
    user.ClearChanges();
    _userRepository.Setup(x => x.LoadAsync(user.Id, _cancellationToken)).ReturnsAsync(user);
    UserDto dto = new()
    {
      Id = user.Id,
      UniqueName = user.UniqueName
    };
    _userQuerier.Setup(x => x.ReadAsync(user, _cancellationToken)).ReturnsAsync(dto);

    SaveUserIdentifierCommand command = new(user.Id, "Google", new SaveUserIdentifierPayload("  123  "));
    UserDto result = await _handler.HandleAsync(command, _cancellationToken);

    Assert.Same(dto, result);
    UserIdentifier identifier = Assert.Single(user.CustomIdentifiers);
    Assert.Equal("Google", identifier.Key);
    Assert.Equal("123", identifier.Value);
    UserIdentifierChanged changed = Assert.IsType<UserIdentifierChanged>(Assert.Single(user.Changes));
    Assert.Equal("Google", changed.Key);
    Assert.Null(changed.Value.Old);
    Assert.Equal("123", changed.Value.New);
    _permissionService.Verify(x => x.CheckAsync(Actions.SaveIdentifier, user, _cancellationToken), Times.Once);
    _userManager.Verify(x => x.EnsureUniqueAsync(user, _cancellationToken), Times.Once);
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
      () => _handler.HandleAsync(new SaveUserIdentifierCommand(id, "Google", new SaveUserIdentifierPayload("123")), _cancellationToken));

    Assert.Equal(realm.Id, exception.Data["RealmId"]);
    Assert.Equal(User.EntityType, exception.Data["EntityType"]);
    Assert.Equal(id.ToString(), exception.Data["AttemptedValue"]);
    Assert.Equal("Id", exception.Data["PropertyName"]);
    _permissionService.Verify(x => x.CheckAsync(It.IsAny<string>(), It.IsAny<object?>(), It.IsAny<CancellationToken>()), Times.Never);
    _userRepository.Verify(x => x.Update(It.IsAny<User>()), Times.Never);
    _applicationContext.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact(DisplayName = "It should throw ValidationException when the key is not a valid identifier.")]
  public async Task Given_InvalidKey_When_HandleAsync_Then_ValidationException()
  {
    SaveUserIdentifierCommand command = new(_faker.Random.Guid(), "123_invalid", new SaveUserIdentifierPayload("123"));

    FluentValidation.ValidationException exception = await Assert.ThrowsAsync<FluentValidation.ValidationException>(
      () => _handler.HandleAsync(command, _cancellationToken));

    Assert.Contains(exception.Errors, error => error.ErrorCode == "IdentifierValidator" && error.PropertyName == "Value");
    _userRepository.Verify(x => x.LoadAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact(DisplayName = "It should throw ValidationException when the value is longer than the maximum.")]
  public async Task Given_LongValue_When_HandleAsync_Then_ValidationException()
  {
    SaveUserIdentifierCommand command = new(_faker.Random.Guid(), "Google", new SaveUserIdentifierPayload(new string('a', byte.MaxValue + 1)));

    FluentValidation.ValidationException exception = await Assert.ThrowsAsync<FluentValidation.ValidationException>(
      () => _handler.HandleAsync(command, _cancellationToken));

    Assert.Contains(exception.Errors, error => error.ErrorCode == "MaximumLengthValidator" && error.PropertyName == "Value");
    _userRepository.Verify(x => x.LoadAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact(DisplayName = "It should not save the identifier when the permission is denied.")]
  public async Task Given_PermissionDenied_When_HandleAsync_Then_NotSaved()
  {
    User user = new UserBuilder().WithUniqueName(_faker.Internet.UserName()).WithParty(_party).Build();
    _userRepository.Setup(x => x.LoadAsync(user.Id, _cancellationToken)).ReturnsAsync(user);
    _permissionService.Setup(x => x.CheckAsync(Actions.SaveIdentifier, user, _cancellationToken))
      .ThrowsAsync(new PermissionDeniedException(_party, Actions.SaveIdentifier, user.GetEntityId(), realmId: null));

    await Assert.ThrowsAsync<PermissionDeniedException>(
      () => _handler.HandleAsync(new SaveUserIdentifierCommand(user.Id, "Google", new SaveUserIdentifierPayload("123")), _cancellationToken));

    Assert.Empty(user.CustomIdentifiers);
    _userRepository.Verify(x => x.Update(It.IsAny<User>()), Times.Never);
    _applicationContext.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact(DisplayName = "It should not save the user when the identifier is already used.")]
  public async Task Given_IdentifierConflict_When_HandleAsync_Then_NotSaved()
  {
    User user = new UserBuilder().WithUniqueName(_faker.Internet.UserName()).Build();
    _userRepository.Setup(x => x.LoadAsync(user.Id, _cancellationToken)).ReturnsAsync(user);
    _userManager.Setup(x => x.EnsureUniqueAsync(user, _cancellationToken))
      .ThrowsAsync(new CustomIdentifierAlreadyUsedException(realmId: null, User.EntityType, user.Id, _faker.Random.Guid(), "Google", "123"));

    await Assert.ThrowsAsync<CustomIdentifierAlreadyUsedException>(
      () => _handler.HandleAsync(new SaveUserIdentifierCommand(user.Id, "Google", new SaveUserIdentifierPayload("123")), _cancellationToken));

    _userRepository.Verify(x => x.Update(It.IsAny<User>()), Times.Never);
    _applicationContext.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
  }
}
