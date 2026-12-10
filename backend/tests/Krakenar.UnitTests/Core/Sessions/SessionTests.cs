using Krakenar.Builders;
using Krakenar.Core.Passwords;
using Krakenar.Core.Sessions.Events;
using Krakenar.Core.Users;

namespace Krakenar.Core.Sessions;

[Trait(Traits.Category, Categories.Unit)]
public class SessionTests
{
  [Fact(DisplayName = "Constructor: it should create an active non-persistent session and raise SessionCreated.")]
  public void Given_NoSecret_When_Constructed_Then_NonPersistentSessionCreated()
  {
    UserAggregate user = new(UserId.NewId(realmId: null), TestValues.UniqueName("ada"));
    DateTime createdOn = new(2026, 12, 9, 12, 0, 0, DateTimeKind.Utc);

    Session session = new(SessionId.NewId(user.RealmId), user, secret: null, customAttributes: null, createdOn);

    Assert.Equal(user.Id, session.UserId);
    Assert.Null(session.SecretHash);
    Assert.False(session.IsPersistent);
    Assert.True(session.IsActive);
    Assert.False(session.IsDeleted);
    Assert.Equal(1, session.Version);
    Assert.Equal(createdOn, session.CreatedOn);
    Assert.Equal(createdOn, session.UpdatedOn);

    SessionCreated @event = Assert.IsType<SessionCreated>(Assert.Single(session.Changes));
    Assert.Equal(user.Id, @event.UserId);
    Assert.Null(@event.SecretHash);
  }

  [Fact(DisplayName = "Constructor: it should create an active persistent session when a secret is provided.")]
  public void Given_Secret_When_Constructed_Then_PersistentSessionCreated()
  {
    UserAggregate user = new(UserId.NewId(realmId: null), TestValues.UniqueName("ada"));
    Password secret = new FakePassword("secret-hash");

    Session session = new(SessionId.NewId(user.RealmId), user, secret);

    Assert.Equal("secret-hash", session.SecretHash);
    Assert.True(session.IsPersistent);
    Assert.True(session.IsActive);

    SessionCreated @event = Assert.IsType<SessionCreated>(Assert.Single(session.Changes));
    Assert.Equal("secret-hash", @event.SecretHash);
  }

  [Fact(DisplayName = "Delete: it should delete the session and raise SessionDeleted.")]
  public void Given_NotDeleted_When_Delete_Then_Deleted()
  {
    Session session = new SessionBuilder().Build();
    session.ClearChanges();
    DateTime deletedOn = new(2026, 12, 9, 13, 0, 0, DateTimeKind.Utc);

    session.Delete(deletedOn);

    Assert.True(session.IsDeleted);
    Assert.Equal(2, session.Version);
    Assert.Equal(deletedOn, session.UpdatedOn);
    Assert.IsType<SessionDeleted>(Assert.Single(session.Changes));
  }

  [Fact(DisplayName = "Delete: it should be a no-op when the session is already deleted.")]
  public void Given_AlreadyDeleted_When_Delete_Then_NoChanges()
  {
    Session session = new SessionBuilder().Build();
    session.Delete();
    session.ClearChanges();

    session.Delete();

    Assert.True(session.IsDeleted);
    Assert.Equal(2, session.Version);
    Assert.Empty(session.Changes);
  }

  [Fact(DisplayName = "SignOut: it should sign out an active session and raise SessionSignedOut.")]
  public void Given_ActiveSession_When_SignOut_Then_SignedOut()
  {
    Session session = new SessionBuilder().Build();
    session.ClearChanges();
    DateTime signedOutOn = new(2026, 12, 9, 14, 0, 0, DateTimeKind.Utc);

    session.SignOut(signedOutOn);

    Assert.False(session.IsActive);
    Assert.Equal(2, session.Version);
    Assert.Equal(signedOutOn, session.UpdatedOn);
    Assert.IsType<SessionSignedOut>(Assert.Single(session.Changes));
  }

  [Fact(DisplayName = "SignOut: it should be a no-op when the session is already signed out.")]
  public void Given_SignedOutSession_When_SignOut_Then_NoChanges()
  {
    Session session = new SessionBuilder().Build();
    session.SignOut();
    session.ClearChanges();

    session.SignOut();

    Assert.False(session.IsActive);
    Assert.Equal(2, session.Version);
    Assert.Empty(session.Changes);
  }

  [Fact(DisplayName = "Renew: it should update the secret hash and raise SessionRenewed.")]
  public void Given_ActivePersistentSession_When_Renew_Then_Renewed()
  {
    Session session = new SessionBuilder().WithSecret(new FakePassword("old-secret")).Build();
    session.ClearChanges();
    DateTime renewedOn = new(2026, 12, 9, 15, 0, 0, DateTimeKind.Utc);

    session.Renew(new FakePassword("new-secret"), customAttributes: null, renewedOn);

    Assert.Equal("new-secret", session.SecretHash);
    Assert.Equal(2, session.Version);
    Assert.Equal(renewedOn, session.UpdatedOn);

    SessionRenewed @event = Assert.IsType<SessionRenewed>(Assert.Single(session.Changes));
    Assert.Equal("new-secret", @event.SecretHash);
  }

  [Fact(DisplayName = "Renew: it should be a no-op when the secret hash is unchanged.")]
  public void Given_SameSecret_When_Renew_Then_NoChanges()
  {
    Session session = new SessionBuilder().WithSecret(new FakePassword("same-secret")).Build();
    session.ClearChanges();

    session.Renew(new FakePassword("same-secret"));

    Assert.Equal(1, session.Version);
    Assert.Empty(session.Changes);
  }

  [Fact(DisplayName = "Renew: it should throw SessionIsNotActiveException when the session is signed out.")]
  public void Given_SignedOutSession_When_Renew_Then_SessionIsNotActiveException()
  {
    Session session = new SessionBuilder().WithSecret(new FakePassword("old-secret")).Build();
    session.SignOut();
    session.ClearChanges();

    Assert.Throws<SessionIsNotActiveException>(() => session.Renew(new FakePassword("new-secret")));
    Assert.Empty(session.Changes);
  }

  [Fact(DisplayName = "Renew: it should throw SessionIsNotPersistentException when the session is not persistent.")]
  public void Given_NonPersistentSession_When_Renew_Then_SessionIsNotPersistentException()
  {
    Session session = new SessionBuilder().Build();
    session.ClearChanges();

    Assert.Throws<SessionIsNotPersistentException>(() => session.Renew(new FakePassword("new-secret")));
    Assert.Empty(session.Changes);
  }
}
