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
public class RenewSessionCommandHandlerTests
{
  private readonly CancellationToken _cancellationToken = default;
  private readonly Faker _faker = new();

  private readonly Mock<IApplicationContext> _applicationContext = new();
  private readonly Mock<IPasswordManager> _passwordManager = new();
  private readonly Mock<IPermissionService> _permissionService = new();
  private readonly Mock<ISessionQuerier> _sessionQuerier = new();
  private readonly Mock<ISessionRepository> _sessionRepository = new();

  private readonly RenewSessionCommandHandler _handler;
  private readonly ActingParty _party;

  public RenewSessionCommandHandlerTests()
  {
    _handler = new RenewSessionCommandHandler(
      _applicationContext.Object,
      _passwordManager.Object,
      _permissionService.Object,
      _sessionQuerier.Object,
      _sessionRepository.Object);

    _party = new ActingPartyBuilder().WithPrincipal(new ActorDtoBuilder().AsUser().Build()).Build();
    _applicationContext.SetupGet(x => x.Party).Returns(_party);
    _applicationContext.SetupGet(x => x.Realm).Returns((Realm?)null);
    _applicationContext.Setup(x => x.SaveChangesAsync(_cancellationToken)).ReturnsAsync(1);
    _permissionService.Setup(x => x.CheckAsync(Actions.Renew, It.IsAny<Session>(), _cancellationToken)).Returns(Task.CompletedTask);
  }

  [Fact(DisplayName = "It should renew a persistent session and return a new refresh token.")]
  public async Task Given_ValidRefreshToken_When_HandleAsync_Then_Renewed()
  {
    string oldSecret = Secret(1);
    string newSecret = Secret(2);
    User user = new UserBuilder().WithUniqueName("admin").Build();
    Session session = new SessionBuilder().WithUser(user).WithSecret(new FakePassword("old-hash", oldSecret)).Build();
    RefreshToken refreshToken = new(session.Id, oldSecret);

    _sessionRepository.Setup(x => x.LoadAsync(session.Id, _cancellationToken)).ReturnsAsync(session);
    _passwordManager.Setup(x => x.Decode("old-hash")).Returns(new FakePassword("old-hash", oldSecret));
    _passwordManager
      .Setup(x => x.GenerateBase64(RefreshToken.SecretLength, out It.Ref<string>.IsAny))
      .Returns((int _, out string generated) =>
      {
        generated = newSecret;
        return new FakePassword("new-hash", newSecret);
      });
    _sessionQuerier.Setup(x => x.ReadAsync(session, _cancellationToken))
      .ReturnsAsync(new SessionDto { Id = session.Id, IsPersistent = true, IsActive = true });

    SessionDto result = await _handler.HandleAsync(new RenewSessionCommand(new RenewSessionPayload(refreshToken.ToString())), _cancellationToken);

    Assert.Equal("new-hash", session.SecretHash);
    Assert.Equal(new RefreshToken(session.Id, newSecret).ToString(), result.RefreshToken);
    _sessionRepository.Verify(x => x.Update(session), Times.Once);
    _applicationContext.Verify(x => x.SaveChangesAsync(_cancellationToken), Times.Once);
  }

  [Fact(DisplayName = "It should throw ValidationException when the refresh token is empty.")]
  public async Task Given_EmptyRefreshToken_When_HandleAsync_Then_ValidationException()
  {
    await Assert.ThrowsAsync<FluentValidation.ValidationException>(
      () => _handler.HandleAsync(new RenewSessionCommand(new RenewSessionPayload(string.Empty)), _cancellationToken));
  }

  [Fact(DisplayName = "It should throw InvalidRefreshTokenException when the token cannot be decoded.")]
  public async Task Given_MalformedToken_When_HandleAsync_Then_InvalidRefreshTokenException()
  {
    InvalidRefreshTokenException exception = await Assert.ThrowsAsync<InvalidRefreshTokenException>(
      () => _handler.HandleAsync(new RenewSessionCommand(new RenewSessionPayload("not-a-token")), _cancellationToken));

    Assert.Equal("not-a-token", exception.Data["RefreshToken"]);
    Assert.Equal("RefreshToken", exception.Data["PropertyName"]);
    Assert.NotNull(exception.InnerException);
  }

  [Fact(DisplayName = "It should throw SessionNotFoundException when the session is missing.")]
  public async Task Given_UnknownSession_When_HandleAsync_Then_SessionNotFoundException()
  {
    Realm realm = new RealmBuilder().WithId(_faker.Random.Guid()).Build();
    _applicationContext.SetupGet(x => x.Realm).Returns(realm);
    RefreshToken refreshToken = new(_faker.Random.Guid(), Secret(3));
    _sessionRepository.Setup(x => x.LoadAsync(refreshToken.SessionId, _cancellationToken)).ReturnsAsync((Session?)null);

    SessionNotFoundException exception = await Assert.ThrowsAsync<SessionNotFoundException>(
      () => _handler.HandleAsync(new RenewSessionCommand(new RenewSessionPayload(refreshToken.ToString())), _cancellationToken));

    Assert.Equal(realm.Id, exception.Data["RealmId"]);
    Assert.Equal(refreshToken.SessionId, exception.Data["SessionId"]);
    Assert.Equal("RefreshToken", exception.Data["PropertyName"]);
  }

  [Fact(DisplayName = "It should throw SessionIsNotPersistentException when the session has no secret.")]
  public async Task Given_EphemeralSession_When_HandleAsync_Then_SessionIsNotPersistentException()
  {
    Session session = new SessionBuilder().WithId(_faker.Random.Guid()).Build();
    RefreshToken refreshToken = new(session.Id, Secret(4));
    _sessionRepository.Setup(x => x.LoadAsync(session.Id, _cancellationToken)).ReturnsAsync(session);

    SessionIsNotPersistentException exception = await Assert.ThrowsAsync<SessionIsNotPersistentException>(
      () => _handler.HandleAsync(new RenewSessionCommand(new RenewSessionPayload(refreshToken.ToString())), _cancellationToken));

    Assert.Equal(session.Id, exception.Data["SessionId"]);
    _sessionRepository.Verify(x => x.Update(It.IsAny<Session>()), Times.Never);
  }

  [Fact(DisplayName = "It should throw IncorrectSessionSecretException when the secret does not match.")]
  public async Task Given_WrongSecret_When_HandleAsync_Then_IncorrectSessionSecretException()
  {
    string stored = Secret(5);
    string attempted = Secret(6);
    Session session = new SessionBuilder().WithSecret(new FakePassword("hash", stored)).Build();
    RefreshToken refreshToken = new(session.Id, attempted);
    _sessionRepository.Setup(x => x.LoadAsync(session.Id, _cancellationToken)).ReturnsAsync(session);
    _passwordManager.Setup(x => x.Decode("hash")).Returns(new FakePassword("hash", stored));

    IncorrectSessionSecretException exception = await Assert.ThrowsAsync<IncorrectSessionSecretException>(
      () => _handler.HandleAsync(new RenewSessionCommand(new RenewSessionPayload(refreshToken.ToString())), _cancellationToken));

    Assert.Equal(session.Id, exception.Data["SessionId"]);
    Assert.Equal(attempted, exception.Data["AttemptedSecret"]);
  }

  private static string Secret(byte fill) => Convert.ToBase64String(Enumerable.Repeat(fill, RefreshToken.SecretLength).ToArray());
}
