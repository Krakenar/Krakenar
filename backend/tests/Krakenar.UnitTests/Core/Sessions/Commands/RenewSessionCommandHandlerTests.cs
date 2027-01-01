using Bogus;
using Krakenar.Builders;
using Krakenar.Contracts.Sessions;
using Krakenar.Core.Passwords;
using Krakenar.Core.Permissions;
using Krakenar.Core.Realms;
using Krakenar.Core.Users;
using Moq;

namespace Krakenar.Core.Sessions.Commands;

[Trait(Traits.Category, Categories.Unit)]
public class RenewSessionCommandHandlerTests
{
  private readonly CancellationToken _cancellationToken;
  private readonly Faker _faker = new();

  private readonly Mock<IApplicationContext> _applicationContext = new();
  private readonly Mock<IPasswordManager> _passwordManager = new();
  private readonly Mock<IPermissionService> _permissionService = new();
  private readonly Mock<ISessionQuerier> _sessionQuerier = new();
  private readonly Mock<ISessionRepository> _sessionRepository = new();

  private readonly RenewSessionCommandHandler _handler;

  public RenewSessionCommandHandlerTests()
  {
    _cancellationToken = default;
    _handler = new RenewSessionCommandHandler(
      _applicationContext.Object,
      _passwordManager.Object,
      _permissionService.Object,
      _sessionQuerier.Object,
      _sessionRepository.Object);

    _permissionService.Setup(x => x.CheckAsync(Actions.Renew, It.IsAny<Session>(), _cancellationToken)).Returns(Task.CompletedTask);
  }

  [Fact(DisplayName = "It should renew a persistent session and return a new refresh token.")]
  public async Task Given_ValidRefreshToken_When_HandleAsync_Then_Renewed()
  {
    string oldSecret = Secret(1);
    string newSecret = Secret(2);
    User user = new(UserId.NewId(realmId: null), TestValues.UniqueName("admin"));
    Session session = new SessionBuilder().WithUser(user).WithSecret(new FakePassword("old-hash", oldSecret)).Build();
    RefreshToken refreshToken = new(session.EntityId, oldSecret);

    _sessionRepository.Setup(x => x.LoadAsync(session.Id, _cancellationToken)).ReturnsAsync(session);
    _passwordManager.Setup(x => x.Verify(oldSecret, "old-hash")).Returns(true);
    _passwordManager
      .Setup(x => x.GenerateBase64(RefreshToken.SecretLength, out It.Ref<string>.IsAny))
      .Returns((int _, out string generated) =>
      {
        generated = newSecret;
        return new FakePassword("new-hash", newSecret);
      });
    _sessionQuerier.Setup(x => x.ReadAsync(session, _cancellationToken))
      .ReturnsAsync(new SessionDto { Id = session.EntityId, IsPersistent = true, IsActive = true });

    SessionDto result = await _handler.HandleAsync(new RenewSessionCommand(new RenewSessionPayload(refreshToken.ToString())), _cancellationToken);

    Assert.Equal("new-hash", session.SecretHash);
    Assert.Equal(new RefreshToken(session.EntityId, newSecret).ToString(), result.RefreshToken);
    _sessionRepository.Verify(x => x.SaveAsync(session, _cancellationToken), Times.Once);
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
      () => _handler.HandleAsync(new RenewSessionCommand(new RenewSessionPayload(new string('x', RefreshToken.EncodedLength))), _cancellationToken));

    Assert.Equal("The specified value is not a valid refresh token.", exception.Message);
    Assert.NotNull(exception.InnerException);
  }

  [Fact(DisplayName = "It should throw SessionNotFoundException when the session is missing.")]
  public async Task Given_UnknownSession_When_HandleAsync_Then_SessionNotFoundException()
  {
    RealmId realmId = RealmId.NewId();
    _applicationContext.SetupGet(x => x.RealmId).Returns(realmId);
    RefreshToken refreshToken = new(_faker.Random.Guid(), Secret(3));
    SessionId sessionId = new(realmId, refreshToken.SessionId);
    _sessionRepository.Setup(x => x.LoadAsync(sessionId, _cancellationToken)).ReturnsAsync((Session?)null);

    await Assert.ThrowsAsync<SessionNotFoundException>(
      () => _handler.HandleAsync(new RenewSessionCommand(new RenewSessionPayload(refreshToken.ToString())), _cancellationToken));
  }

  [Fact(DisplayName = "It should throw SessionIsNotPersistentException when the session has no secret.")]
  public async Task Given_EphemeralSession_When_HandleAsync_Then_SessionIsNotPersistentException()
  {
    Session session = new SessionBuilder().WithId(_faker.Random.Guid()).Build();
    RefreshToken refreshToken = new(session.EntityId, Secret(4));
    _sessionRepository.Setup(x => x.LoadAsync(session.Id, _cancellationToken)).ReturnsAsync(session);

    await Assert.ThrowsAsync<SessionIsNotPersistentException>(
      () => _handler.HandleAsync(new RenewSessionCommand(new RenewSessionPayload(refreshToken.ToString())), _cancellationToken));

    _sessionRepository.Verify(x => x.SaveAsync(It.IsAny<Session>(), It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact(DisplayName = "It should throw IncorrectSessionSecretException when the secret does not match.")]
  public async Task Given_WrongSecret_When_HandleAsync_Then_IncorrectSessionSecretException()
  {
    string stored = Secret(5);
    string attempted = Secret(6);
    Session session = new SessionBuilder().WithSecret(new FakePassword("hash", stored)).Build();
    RefreshToken refreshToken = new(session.EntityId, attempted);
    _sessionRepository.Setup(x => x.LoadAsync(session.Id, _cancellationToken)).ReturnsAsync(session);
    _passwordManager.Setup(x => x.Decode("hash")).Returns(new FakePassword("hash", stored));

    await Assert.ThrowsAsync<IncorrectSessionSecretException>(
      () => _handler.HandleAsync(new RenewSessionCommand(new RenewSessionPayload(refreshToken.ToString())), _cancellationToken));
  }

  private static string Secret(byte fill) => Convert.ToBase64String(Enumerable.Repeat(fill, RefreshToken.SecretLength).ToArray());
}
