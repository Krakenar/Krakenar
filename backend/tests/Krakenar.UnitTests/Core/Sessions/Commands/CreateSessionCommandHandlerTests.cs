using Bogus;
using Krakenar.Builders;
using Krakenar.Contracts.Sessions;
using Krakenar.Core.Actors;
using Krakenar.Core.Passwords;
using Krakenar.Core.Permissions;
using Krakenar.Core.Realms;
using Krakenar.Core.Users;
using Moq;

namespace Krakenar.Core.Sessions.Commands;

[Trait(Traits.Category, Categories.Unit)]
public class CreateSessionCommandHandlerTests
{
  private readonly CancellationToken _cancellationToken = default;
  private readonly Faker _faker = new();

  private readonly Mock<IApplicationContext> _applicationContext = new();
  private readonly Mock<IPasswordManager> _passwordManager = new();
  private readonly Mock<IPermissionService> _permissionService = new();
  private readonly Mock<ISessionQuerier> _sessionQuerier = new();
  private readonly Mock<ISessionRepository> _sessionRepository = new();
  private readonly Mock<IUserManager> _userManager = new();
  private readonly Mock<IUserRepository> _userRepository = new();

  private readonly CreateSessionCommandHandler _handler;
  private readonly ActingParty _party;

  public CreateSessionCommandHandlerTests()
  {
    _handler = new CreateSessionCommandHandler(
      _applicationContext.Object,
      _passwordManager.Object,
      _permissionService.Object,
      _sessionQuerier.Object,
      _sessionRepository.Object,
      _userManager.Object,
      _userRepository.Object);

    _party = new ActingPartyBuilder().WithPrincipal(new ActorDtoBuilder().AsSystem().Build()).Build();
    _applicationContext.SetupGet(x => x.Party).Returns(_party);
    _applicationContext.SetupGet(x => x.Realm).Returns((Realm?)null);
    _applicationContext.Setup(x => x.SaveChangesAsync(_cancellationToken)).ReturnsAsync(1);
    _permissionService.Setup(x => x.CheckAsync(Actions.CreateSession, It.IsAny<User>(), _cancellationToken)).Returns(Task.CompletedTask);
    _userManager.Setup(x => x.AuthenticateAsync(It.IsAny<User>(), _cancellationToken)).Returns(Task.CompletedTask);
  }

  [Fact(DisplayName = "It should create an ephemeral session.")]
  public async Task Given_EphemeralPayload_When_HandleAsync_Then_SessionCreatedWithoutRefreshToken()
  {
    User user = new UserBuilder().WithUniqueName(_faker.Internet.UserName()).Build();
    user.Authenticate(new DateTime(2026, 1, 2, 3, 4, 5, DateTimeKind.Utc));
    _userManager.Setup(x => x.ResolveAsync(user.UniqueName, true, _cancellationToken)).ReturnsAsync(user);
    SessionDto dto = new() { Id = _faker.Random.Guid(), IsPersistent = false, IsActive = true };
    _sessionQuerier.Setup(x => x.ReadAsync(It.IsAny<Session>(), _cancellationToken)).ReturnsAsync(dto);

    SessionDto result = await _handler.HandleAsync(new CreateSessionCommand(new CreateSessionPayload(user.UniqueName)), _cancellationToken);

    Assert.Same(dto, result);
    Assert.Null(result.RefreshToken);
    _passwordManager.Verify(x => x.GenerateBase64(It.IsAny<int>(), out It.Ref<string>.IsAny), Times.Never);
    _userRepository.Verify(x => x.Update(user), Times.Once);
    _sessionRepository.Verify(x => x.Add(It.Is<Session>(session => !session.IsPersistent && session.User == user)), Times.Once);
    _applicationContext.Verify(x => x.SaveChangesAsync(_cancellationToken), Times.Once);
    _userManager.Verify(x => x.AuthenticateAsync(user, _cancellationToken), Times.Once);
  }

  [Fact(DisplayName = "It should create a persistent session and return a refresh token.")]
  public async Task Given_PersistentPayload_When_HandleAsync_Then_RefreshTokenReturned()
  {
    User user = new UserBuilder().WithUniqueName("admin").Build();
    user.Authenticate();
    _userManager.Setup(x => x.ResolveAsync("admin", true, _cancellationToken)).ReturnsAsync(user);

    string secret = Convert.ToBase64String(Enumerable.Repeat((byte)9, RefreshToken.SecretLength).ToArray());
    FakePassword password = new("hashed", secret);
    _passwordManager
      .Setup(x => x.GenerateBase64(RefreshToken.SecretLength, out It.Ref<string>.IsAny))
      .Returns((int _, out string generated) =>
      {
        generated = secret;
        return password;
      });

    Session? created = null;
    _sessionRepository.Setup(x => x.Add(It.IsAny<Session>())).Callback<Session>(session => created = session);
    _sessionQuerier.Setup(x => x.ReadAsync(It.IsAny<Session>(), _cancellationToken))
      .ReturnsAsync((Session session, CancellationToken _) => new SessionDto { Id = session.Id, IsPersistent = true, IsActive = true });

    SessionDto result = await _handler.HandleAsync(
      new CreateSessionCommand(new CreateSessionPayload("admin", isPersistent: true)),
      _cancellationToken);

    Assert.NotNull(created);
    Assert.True(created.IsPersistent);
    Assert.Equal("hashed", created.SecretHash);
    Assert.Equal(new RefreshToken(created.Id, secret).ToString(), result.RefreshToken);
  }

  [Fact(DisplayName = "It should throw ValidationException when the payload is invalid.")]
  public async Task Given_InvalidPayload_When_HandleAsync_Then_ValidationException()
  {
    await Assert.ThrowsAsync<FluentValidation.ValidationException>(
      () => _handler.HandleAsync(new CreateSessionCommand(new CreateSessionPayload(string.Empty)), _cancellationToken));

    _userManager.Verify(x => x.ResolveAsync(It.IsAny<string>(), It.IsAny<bool>(), It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact(DisplayName = "It should throw EntityNotFoundException when the user cannot be resolved.")]
  public async Task Given_UnknownUser_When_HandleAsync_Then_EntityNotFoundException()
  {
    Realm realm = new RealmBuilder().WithId(_faker.Random.Guid()).Build();
    _applicationContext.SetupGet(x => x.Realm).Returns(realm);
    _userManager.Setup(x => x.ResolveAsync("missing", true, _cancellationToken)).ReturnsAsync((User?)null);

    EntityNotFoundException exception = await Assert.ThrowsAsync<EntityNotFoundException>(
      () => _handler.HandleAsync(new CreateSessionCommand(new CreateSessionPayload("missing")), _cancellationToken));

    Assert.Equal(realm.Id, exception.Data["RealmId"]);
    Assert.Equal(User.EntityType, exception.Data["EntityType"]);
    Assert.Equal("missing", exception.Data["AttemptedValue"]);
    Assert.Equal("User", exception.Data["PropertyName"]);
    _sessionRepository.Verify(x => x.Add(It.IsAny<Session>()), Times.Never);
  }

  [Fact(DisplayName = "It should propagate permission failures before creating the session.")]
  public async Task Given_PermissionDenied_When_HandleAsync_Then_NotCreated()
  {
    User user = new UserBuilder().WithUniqueName("admin").Build();
    _userManager.Setup(x => x.ResolveAsync("admin", true, _cancellationToken)).ReturnsAsync(user);
    _permissionService
      .Setup(x => x.CheckAsync(Actions.CreateSession, user, _cancellationToken))
      .ThrowsAsync(new PermissionDeniedException(_party, Actions.CreateSession, user.GetEntityId(), null));

    await Assert.ThrowsAsync<PermissionDeniedException>(
      () => _handler.HandleAsync(new CreateSessionCommand(new CreateSessionPayload("admin")), _cancellationToken));

    _userManager.Verify(x => x.AuthenticateAsync(It.IsAny<User>(), It.IsAny<CancellationToken>()), Times.Never);
    _sessionRepository.Verify(x => x.Add(It.IsAny<Session>()), Times.Never);
  }
}
