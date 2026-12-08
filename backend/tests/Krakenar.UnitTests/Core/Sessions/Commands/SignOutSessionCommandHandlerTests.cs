using Bogus;
using Krakenar.Builders;
using Krakenar.Contracts.Sessions;
using Krakenar.Core.Actors;
using Krakenar.Core.Permissions;
using Krakenar.Core.Realms;
using Krakenar.Core.Users;
using Moq;

namespace Krakenar.Core.Sessions.Commands;

[Trait(Traits.Category, Categories.Unit)]
public class SignOutSessionCommandHandlerTests
{
  private readonly CancellationToken _cancellationToken = default;
  private readonly Faker _faker = new();

  private readonly Mock<IApplicationContext> _applicationContext = new();
  private readonly Mock<IPermissionService> _permissionService = new();
  private readonly Mock<ISessionQuerier> _sessionQuerier = new();
  private readonly Mock<ISessionRepository> _sessionRepository = new();

  private readonly SignOutSessionCommandHandler _handler;
  private readonly ActingParty _party;

  public SignOutSessionCommandHandlerTests()
  {
    _handler = new SignOutSessionCommandHandler(
      _applicationContext.Object,
      _permissionService.Object,
      _sessionQuerier.Object,
      _sessionRepository.Object);

    _party = new ActingPartyBuilder().WithPrincipal(new ActorDtoBuilder().AsSystem().Build()).Build();
    _applicationContext.SetupGet(x => x.Party).Returns(_party);
    _applicationContext.SetupGet(x => x.Realm).Returns((Realm?)null);
    _applicationContext.Setup(x => x.SaveChangesAsync(_cancellationToken)).ReturnsAsync(1);
    _permissionService.Setup(x => x.CheckAsync(Actions.SignOut, It.IsAny<Session>(), _cancellationToken)).Returns(Task.CompletedTask);
  }

  [Fact(DisplayName = "It should sign out an active session.")]
  public async Task Given_ActiveSession_When_HandleAsync_Then_SignedOut()
  {
    User user = new UserBuilder().WithUniqueName(_faker.Internet.UserName()).Build();
    Session session = new SessionBuilder().WithUser(user).Build();
    SessionDto dto = new() { Id = session.Id, IsActive = false };
    _sessionRepository.Setup(x => x.LoadAsync(session.Id, _cancellationToken)).ReturnsAsync(session);
    _sessionQuerier.Setup(x => x.ReadAsync(session, _cancellationToken)).ReturnsAsync(dto);

    SessionDto result = await _handler.HandleAsync(new SignOutSessionCommand(session.Id), _cancellationToken);

    Assert.Same(dto, result);
    Assert.False(session.IsActive);
    Assert.Equal(_party.Principal.GetActorId(), session.SignedOutBy);
    Assert.NotNull(session.SignedOutOn);
    _permissionService.Verify(x => x.CheckAsync(Actions.SignOut, session, _cancellationToken), Times.Once);
    _sessionRepository.Verify(x => x.Update(session), Times.Once);
    _applicationContext.Verify(x => x.SaveChangesAsync(_cancellationToken), Times.Once);
  }

  [Fact(DisplayName = "It should still save when the session is already signed out.")]
  public async Task Given_AlreadySignedOut_When_HandleAsync_Then_Saved()
  {
    Session session = new SessionBuilder().Build();
    DateTime signedOutOn = new(2026, 2, 3, 4, 5, 6, DateTimeKind.Utc);
    session.SignOut(signedOutOn, _party);
    _sessionRepository.Setup(x => x.LoadAsync(session.Id, _cancellationToken)).ReturnsAsync(session);
    _sessionQuerier.Setup(x => x.ReadAsync(session, _cancellationToken)).ReturnsAsync(new SessionDto { Id = session.Id, IsActive = false });

    await _handler.HandleAsync(new SignOutSessionCommand(session.Id), _cancellationToken);

    Assert.Equal(signedOutOn, session.SignedOutOn);
    _sessionRepository.Verify(x => x.Update(session), Times.Once);
    _applicationContext.Verify(x => x.SaveChangesAsync(_cancellationToken), Times.Once);
  }

  [Fact(DisplayName = "It should throw EntityNotFoundException when the session is missing.")]
  public async Task Given_NotFound_When_HandleAsync_Then_EntityNotFoundException()
  {
    Realm realm = new RealmBuilder().WithId(_faker.Random.Guid()).Build();
    _applicationContext.SetupGet(x => x.Realm).Returns(realm);
    Guid id = _faker.Random.Guid();
    _sessionRepository.Setup(x => x.LoadAsync(id, _cancellationToken)).ReturnsAsync((Session?)null);

    EntityNotFoundException exception = await Assert.ThrowsAsync<EntityNotFoundException>(
      () => _handler.HandleAsync(new SignOutSessionCommand(id), _cancellationToken));

    Assert.Equal(realm.Id, exception.Data["RealmId"]);
    Assert.Equal(Session.EntityType, exception.Data["EntityType"]);
    Assert.Equal(id.ToString(), exception.Data["AttemptedValue"]);
    Assert.Equal("Id", exception.Data["PropertyName"]);
    _permissionService.Verify(x => x.CheckAsync(It.IsAny<string>(), It.IsAny<object?>(), It.IsAny<CancellationToken>()), Times.Never);
  }
}
