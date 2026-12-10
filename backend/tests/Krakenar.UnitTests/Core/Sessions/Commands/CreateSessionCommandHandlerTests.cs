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
      _userManager.Object);

    _party = new ActingPartyBuilder().WithPrincipal(new ActorDtoBuilder().AsSystem().Build()).Build();
    _applicationContext.SetupGet(x => x.Party).Returns(_party);
    _applicationContext.SetupGet(x => x.Realm).Returns((Realm?)null);
    _permissionService.Setup(x => x.CheckAsync(Actions.CreateSession, It.IsAny<UserAggregate>(), _cancellationToken)).Returns(Task.CompletedTask);
  }

  [Fact(DisplayName = "It should create an ephemeral session.")]
  public async Task Given_EphemeralPayload_When_HandleAsync_Then_SessionCreatedWithoutRefreshToken()
  {
    UserAggregate user = new(UserId.NewId(realmId: null), TestValues.UniqueName(_faker.Internet.UserName()));
    _userManager.Setup(x => x.ResolveAsync(user.UniqueName.Value, true, _cancellationToken)).ReturnsAsync(user);
    SessionDto dto = new() { Id = _faker.Random.Guid(), IsPersistent = false, IsActive = true };
    _sessionQuerier.Setup(x => x.ReadAsync(It.IsAny<Session>(), _cancellationToken)).ReturnsAsync(dto);

    SessionDto result = await _handler.HandleAsync(new CreateSessionCommand(new CreateSessionPayload(user.UniqueName.Value)), _cancellationToken);

    Assert.Same(dto, result);
    Assert.Null(result.RefreshToken);
    _passwordManager.Verify(x => x.GenerateBase64(It.IsAny<int>(), out It.Ref<string>.IsAny), Times.Never);
    _sessionRepository.Verify(x => x.SaveAsync(It.Is<Session>(session => !session.IsPersistent && session.UserId.Equals(user.Id)), _cancellationToken), Times.Once);
  }

  [Fact(DisplayName = "It should create a persistent session and return a refresh token.")]
  public async Task Given_PersistentPayload_When_HandleAsync_Then_RefreshTokenReturned()
  {
    UserAggregate user = new(UserId.NewId(realmId: null), TestValues.UniqueName("admin"));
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
    _sessionRepository.Setup(x => x.SaveAsync(It.IsAny<Session>(), _cancellationToken))
      .Callback<Session, CancellationToken>((session, _) => created = session)
      .Returns(Task.CompletedTask);
    _sessionQuerier.Setup(x => x.ReadAsync(It.IsAny<Session>(), _cancellationToken))
      .ReturnsAsync((Session session, CancellationToken _) => new SessionDto { Id = session.EntityId, IsPersistent = true, IsActive = true });

    SessionDto result = await _handler.HandleAsync(
      new CreateSessionCommand(new CreateSessionPayload("admin", isPersistent: true)),
      _cancellationToken);

    Assert.NotNull(created);
    Assert.True(created.IsPersistent);
    Assert.Equal("hashed", created.SecretHash);
    Assert.Equal(new RefreshToken(created.EntityId, secret).ToString(), result.RefreshToken);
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
    _userManager.Setup(x => x.ResolveAsync("missing", true, _cancellationToken)).ReturnsAsync((UserAggregate?)null);

    EntityNotFoundException exception = await Assert.ThrowsAsync<EntityNotFoundException>(
      () => _handler.HandleAsync(new CreateSessionCommand(new CreateSessionPayload("missing")), _cancellationToken));

    Assert.Equal(realm.Id, exception.Data["RealmId"]);
    Assert.Equal(User.EntityType, exception.Data["EntityType"]);
    Assert.Equal("missing", exception.Data["AttemptedValue"]);
    Assert.Equal("User", exception.Data["PropertyName"]);
    _sessionRepository.Verify(x => x.SaveAsync(It.IsAny<Session>(), It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact(DisplayName = "It should propagate permission failures before creating the session.")]
  public async Task Given_PermissionDenied_When_HandleAsync_Then_NotCreated()
  {
    UserAggregate user = new(UserId.NewId(realmId: null), TestValues.UniqueName("admin"));
    _userManager.Setup(x => x.ResolveAsync("admin", true, _cancellationToken)).ReturnsAsync(user);
    _permissionService
      .Setup(x => x.CheckAsync(Actions.CreateSession, user, _cancellationToken))
      .ThrowsAsync(new PermissionDeniedException(_party, Actions.CreateSession, new EntityId(User.EntityType, user.EntityId, null), null));

    await Assert.ThrowsAsync<PermissionDeniedException>(
      () => _handler.HandleAsync(new CreateSessionCommand(new CreateSessionPayload("admin")), _cancellationToken));

    _sessionRepository.Verify(x => x.SaveAsync(It.IsAny<Session>(), It.IsAny<CancellationToken>()), Times.Never);
  }
}
