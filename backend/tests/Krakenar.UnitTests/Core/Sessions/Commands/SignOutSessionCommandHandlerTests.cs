using Bogus;
using Krakenar.Builders;
using Krakenar.Contracts.Sessions;
using Krakenar.Core.Permissions;
using Krakenar.Core.Realms;
using Krakenar.Core.Users;
using Moq;

namespace Krakenar.Core.Sessions.Commands;

[Trait(Traits.Category, Categories.Unit)]
public class SignOutSessionCommandHandlerTests
{
  private readonly CancellationToken _cancellationToken;
  private readonly Faker _faker = new();

  private readonly Mock<IApplicationContext> _applicationContext = new();
  private readonly Mock<IPermissionService> _permissionService = new();
  private readonly Mock<ISessionQuerier> _sessionQuerier = new();
  private readonly Mock<ISessionRepository> _sessionRepository = new();

  private readonly SignOutSessionCommandHandler _handler;

  public SignOutSessionCommandHandlerTests()
  {
    _cancellationToken = default;
    _handler = new SignOutSessionCommandHandler(
      _applicationContext.Object,
      _permissionService.Object,
      _sessionQuerier.Object,
      _sessionRepository.Object);

    _permissionService.Setup(x => x.CheckAsync(Actions.SignOut, It.IsAny<Session>(), _cancellationToken)).Returns(Task.CompletedTask);
  }

  [Fact(DisplayName = "It should sign out an active session.")]
  public async Task Given_ActiveSession_When_HandleAsync_Then_SignedOut()
  {
    User user = new(UserId.NewId(realmId: null), TestValues.UniqueName(_faker.Internet.UserName()));
    Session session = new SessionBuilder().WithUser(user).Build();
    SessionDto dto = new() { Id = session.EntityId, IsActive = false };
    _sessionRepository.Setup(x => x.LoadAsync(session.Id, _cancellationToken)).ReturnsAsync(session);
    _sessionQuerier.Setup(x => x.ReadAsync(session, _cancellationToken)).ReturnsAsync(dto);

    SessionDto result = await _handler.HandleAsync(new SignOutSessionCommand(session.EntityId), _cancellationToken);

    Assert.Same(dto, result);
    Assert.False(session.IsActive);
    _permissionService.Verify(x => x.CheckAsync(Actions.SignOut, session, _cancellationToken), Times.Once);
    _sessionRepository.Verify(x => x.SaveAsync(session, _cancellationToken), Times.Once);
  }

  [Fact(DisplayName = "It should still save when the session is already signed out.")]
  public async Task Given_AlreadySignedOut_When_HandleAsync_Then_Saved()
  {
    Session session = new SessionBuilder().Build();
    DateTime signedOutOn = new(2026, 2, 3, 4, 5, 6, DateTimeKind.Utc);
    session.SignOut(signedOutOn);
    _sessionRepository.Setup(x => x.LoadAsync(session.Id, _cancellationToken)).ReturnsAsync(session);
    _sessionQuerier.Setup(x => x.ReadAsync(session, _cancellationToken)).ReturnsAsync(new SessionDto { Id = session.EntityId, IsActive = false });

    await _handler.HandleAsync(new SignOutSessionCommand(session.EntityId), _cancellationToken);

    Assert.Equal(signedOutOn, session.UpdatedOn);
    _sessionRepository.Verify(x => x.SaveAsync(session, _cancellationToken), Times.Once);
  }

  [Fact(DisplayName = "It should throw EntityNotFoundException when the session is missing.")]
  public async Task Given_NotFound_When_HandleAsync_Then_EntityNotFoundException()
  {
    RealmId realmId = RealmId.NewId();
    _applicationContext.SetupGet(x => x.RealmId).Returns(realmId);
    Guid id = _faker.Random.Guid();
    SessionId sessionId = new(realmId, id);
    _sessionRepository.Setup(x => x.LoadAsync(sessionId, _cancellationToken)).ReturnsAsync((Session?)null);

    await Assert.ThrowsAsync<EntityNotFoundException>(
      () => _handler.HandleAsync(new SignOutSessionCommand(id), _cancellationToken));

    _permissionService.Verify(x => x.CheckAsync(It.IsAny<string>(), It.IsAny<object?>(), It.IsAny<CancellationToken>()), Times.Never);
  }
}
