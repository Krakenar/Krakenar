using Bogus;
using Krakenar.Builders;
using Krakenar.Core.Actors;
using Krakenar.Core.Realms;
using Krakenar.Core.Sessions.Events;
using Krakenar.Core.Users;
using Logitar;

namespace Krakenar.Core.Sessions;

[Trait(Traits.Category, Categories.Unit)]
public class SessionTests
{
  private readonly Faker _faker = new();

  [Fact(DisplayName = "It should construct an ephemeral session for a user.")]
  public void Given_UserWithoutSecret_When_ctor_Then_EphemeralSession()
  {
    ActingParty party = new ActingPartyBuilder().WithPrincipal(new ActorDtoBuilder().AsSystem().Build()).Build();
    Realm realm = new RealmBuilder().WithId(_faker.Random.Guid()).Build();
    User user = new UserBuilder().WithUniqueName("admin").WithRealm(realm).WithParty(party).Build();
    Guid id = _faker.Random.Guid();
    DateTime createdOn = new(2026, 3, 4, 5, 6, 7, DateTimeKind.Local);
    string key = Key();
    string value = $"  {_faker.Commerce.Product()}  ";

    Session session = new SessionBuilder()
      .WithUser(user)
      .WithId(id)
      .WithCreatedOn(createdOn)
      .WithParty(party)
      .WithCustomAttribute(key, value)
      .Build();

    Assert.Equal(id, session.Id);
    Assert.Same(user, session.User);
    Assert.Equal(user.UserId, session.UserId);
    Assert.Same(realm, session.Realm);
    Assert.Equal(realm.RealmId, session.RealmId);
    Assert.Null(session.SecretHash);
    Assert.False(session.IsPersistent);
    Assert.True(session.IsActive);
    Assert.Null(session.SignedOutOn);
    Assert.Equal(createdOn.AsUniversalTime(), session.CreatedOn);
    Assert.Equal(DateTimeKind.Utc, session.CreatedOn.Kind);
    Assert.Equal(party.Principal.GetActorId(), session.CreatedBy);
    Assert.Equal(value.Trim(), CustomAttributesHelper.Decode(session.CustomAttributes)[key]);

    SessionCreated created = Assert.IsType<SessionCreated>(Assert.Single(session.Changes));
    Assert.Equal(user.Id, created.UserId);
    Assert.Null(created.SecretHash);
    Assert.Equal(value.Trim(), created.CustomAttributes[key]);
  }

  [Fact(DisplayName = "It should construct a persistent session when a secret is supplied.")]
  public void Given_Secret_When_ctor_Then_PersistentSession()
  {
    User user = new UserBuilder().WithUniqueName(_faker.Internet.UserName()).Build();
    FakePassword secret = new("encoded-secret", "plain");

    Session session = new SessionBuilder().WithUser(user).WithSecret(secret).Build();

    Assert.True(session.IsPersistent);
    Assert.Equal("encoded-secret", session.SecretHash);
    Assert.Equal("encoded-secret", Assert.IsType<SessionCreated>(Assert.Single(session.Changes)).SecretHash);
  }

  [Fact(DisplayName = "It should generate an identifier when none is supplied.")]
  public void Given_NoId_When_ctor_Then_IdGenerated()
  {
    Session session = new SessionBuilder().Build();

    Assert.NotEqual(Guid.Empty, session.Id);
    Assert.Equal(1, session.Version);
    Assert.Contains(Session.EntityType, session.EntityId);
  }

  [Fact(DisplayName = "SignOut: it should sign out an active session and store UTC.")]
  public void Given_ActiveSession_When_SignOut_Then_SignedOut()
  {
    ActingParty party = new ActingPartyBuilder()
      .WithPrincipal(new ActorDtoBuilder().AsApiKey().Build())
      .WithSubject(new UserDtoBuilder().WithUniqueName(_faker.Internet.UserName()).Build())
      .Build();
    Session session = new SessionBuilder().WithParty(party).Build();
    session.ClearChanges();
    DateTime signedOutOn = new(2026, 4, 5, 6, 7, 8, DateTimeKind.Unspecified);

    session.SignOut(signedOutOn, party);

    Assert.False(session.IsActive);
    Assert.Equal(party.Subject!.GetActorId(), session.SignedOutBy);
    Assert.Equal(signedOutOn.AsUniversalTime(), session.SignedOutOn);
    Assert.Equal(DateTimeKind.Utc, session.SignedOutOn!.Value.Kind);
    SessionSignedOut @event = Assert.IsType<SessionSignedOut>(Assert.Single(session.Changes));
    Assert.Equal(signedOutOn.AsUniversalTime(), @event.OccurredOn);
  }

  [Fact(DisplayName = "SignOut: it should ignore a session that is already signed out.")]
  public void Given_SignedOutSession_When_SignOut_Then_Ignored()
  {
    Session session = new SessionBuilder().Build();
    DateTime first = new(2026, 1, 2, 3, 4, 5, DateTimeKind.Utc);
    session.SignOut(first);
    session.ClearChanges();

    session.SignOut(new DateTime(2026, 8, 9, 10, 11, 12, DateTimeKind.Utc));

    Assert.False(session.HasChanges);
    Assert.Equal(first, session.SignedOutOn);
  }

  [Fact(DisplayName = "Renew: it should replace the secret and merge custom attributes.")]
  public void Given_ActiveSession_When_Renew_Then_SecretAndAttributesUpdated()
  {
    Session session = new SessionBuilder()
      .WithSecret(new FakePassword("old-hash"))
      .WithCustomAttribute("keep", "one")
      .Build();
    session.ClearChanges();
    FakePassword next = new("new-hash");
    DateTime renewedOn = new(2026, 5, 6, 7, 8, 9, DateTimeKind.Local);

    session.Renew(next, [new CustomAttribute(new Identifier("added"), "two")], renewedOn);

    Assert.Equal("new-hash", session.SecretHash);
    IReadOnlyDictionary<string, string> attributes = CustomAttributesHelper.Decode(session.CustomAttributes);
    Assert.Equal("one", attributes["keep"]);
    Assert.Equal("two", attributes["added"]);
    Assert.Equal(renewedOn.AsUniversalTime(), session.UpdatedOn);
    SessionRenewed renewed = Assert.IsType<SessionRenewed>(Assert.Single(session.Changes));
    Assert.Equal("new-hash", renewed.SecretHash);
    Assert.Equal("one", renewed.CustomAttibutes.Old!["keep"]);
    Assert.Equal("two", renewed.CustomAttibutes.New!["added"]);
  }

  [Fact(DisplayName = "Renew: it should throw SessionIsNotActiveException when the session is signed out.")]
  public void Given_SignedOutSession_When_Renew_Then_SessionIsNotActiveException()
  {
    Realm realm = new RealmBuilder().WithId(_faker.Random.Guid()).Build();
    User user = new UserBuilder().WithUniqueName("admin").WithRealm(realm).Build();
    Session session = new SessionBuilder().WithUser(user).WithId(_faker.Random.Guid()).Build();
    session.SignOut(new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc));

    SessionIsNotActiveException exception = Assert.Throws<SessionIsNotActiveException>(
      () => session.Renew(new FakePassword("hash")));

    Assert.Equal(realm.Id, exception.Data["RealmId"]);
    Assert.Equal(session.Id, exception.Data["SessionId"]);
    Assert.Equal("The specified session is not active.", exception.Message);
  }

  [Fact(DisplayName = "Renew: it should allow renewing an ephemeral session at the aggregate level.")]
  public void Given_EphemeralSession_When_Renew_Then_BecomesPersistent()
  {
    Session session = new SessionBuilder().Build();
    Assert.False(session.IsPersistent);
    session.ClearChanges();

    session.Renew(new FakePassword("now-persistent"));

    Assert.True(session.IsPersistent);
    Assert.Equal("now-persistent", session.SecretHash);
  }

  [Fact(DisplayName = "Equals: it should compare sessions by entity identifier.")]
  public void Given_SameEntityId_When_Equals_Then_Equal()
  {
    Guid id = _faker.Random.Guid();
    User user = new UserBuilder().WithUniqueName("admin").Build();
    Session left = new SessionBuilder().WithUser(user).WithId(id).Build();
    Session right = new SessionBuilder().WithUser(user).WithId(id).Build();
    Session other = new SessionBuilder().WithUser(user).WithId(_faker.Random.Guid()).Build();

    Assert.Equal(left, right);
    Assert.Equal(left.GetHashCode(), right.GetHashCode());
    Assert.NotEqual(left, other);
  }

  private string Key() => _faker.Random.String2(8, "abcdefghijklmnopqrstuvwxyz");
}
