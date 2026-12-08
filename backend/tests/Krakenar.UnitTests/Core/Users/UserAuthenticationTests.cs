using Bogus;
using Krakenar.Builders;
using Krakenar.Core.Actors;
using Krakenar.Core.Realms;
using Krakenar.Core.Users.Events;
using Logitar;

namespace Krakenar.Core.Users;

[Trait(Traits.Category, Categories.Unit)]
public class UserAuthenticationTests
{
  private readonly Faker _faker = new();

  [Fact(DisplayName = "Authenticate: it should store the authentication time in UTC.")]
  public void Given_EnabledUser_When_Authenticate_Then_AuthenticatedOnUtc()
  {
    User user = new UserBuilder().WithUniqueName(_faker.Internet.UserName()).Build();
    DateTime authenticatedOn = new(2026, 6, 7, 8, 9, 10, DateTimeKind.Local);

    user.Authenticate(authenticatedOn);

    Assert.True(user.HasAuthenticated);
    Assert.Equal(authenticatedOn.AsUniversalTime(), user.AuthenticatedOn);
    Assert.Equal(DateTimeKind.Utc, user.AuthenticatedOn!.Value.Kind);
  }

  [Fact(DisplayName = "Authenticate: it should default to now when no time is supplied.")]
  public void Given_NoMoment_When_Authenticate_Then_UsesNow()
  {
    User user = new UserBuilder().WithUniqueName("admin").Build();
    DateTime before = DateTime.UtcNow.AddSeconds(-1);

    user.Authenticate();

    Assert.True(user.AuthenticatedOn >= before);
    Assert.Equal(DateTimeKind.Utc, user.AuthenticatedOn!.Value.Kind);
  }

  [Fact(DisplayName = "Authenticate: it should throw UserIsDisabledException when the user is disabled.")]
  public void Given_DisabledUser_When_Authenticate_Then_UserIsDisabledException()
  {
    Realm realm = new RealmBuilder().WithId(_faker.Random.Guid()).Build();
    User user = new UserBuilder().WithUniqueName("admin").WithRealm(realm).Build();
    user.Disable(new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc));

    UserIsDisabledException exception = Assert.Throws<UserIsDisabledException>(() => user.Authenticate());

    Assert.Equal(realm.Id, exception.Data["RealmId"]);
    Assert.Equal(user.Id, exception.Data["UserId"]);
    Assert.False(user.HasAuthenticated);
  }

  [Fact(DisplayName = "ChangePassword: it should store the password hash and audit fields.")]
  public void Given_Password_When_ChangePassword_Then_Stored()
  {
    ActingParty party = new ActingPartyBuilder().WithPrincipal(new ActorDtoBuilder().AsUser().Build()).Build();
    User user = new UserBuilder().WithUniqueName("admin").WithParty(party).Build();
    user.ClearChanges();
    DateTime changedOn = new(2026, 3, 4, 5, 6, 7, DateTimeKind.Unspecified);

    user.ChangePassword(new FakePassword("new-hash"), changedOn, party);

    Assert.True(user.HasPassword);
    Assert.Equal("new-hash", user.PasswordHash);
    Assert.Equal(party.Principal.GetActorId(), user.PasswordChangedBy);
    Assert.Equal(changedOn.AsUniversalTime(), user.PasswordChangedOn);
    UserPasswordChanged @event = Assert.IsType<UserPasswordChanged>(Assert.Single(user.Changes));
    Assert.Equal("new-hash", @event.PasswordHash);
    Assert.Equal(changedOn.AsUniversalTime(), @event.OccurredOn);
  }

  [Fact(DisplayName = "ResetPassword: it should replace the password hash.")]
  public void Given_Password_When_ResetPassword_Then_Replaced()
  {
    User user = new UserBuilder().WithUniqueName("admin").Build();
    user.ChangePassword(new FakePassword("old-hash"));
    user.ClearChanges();
    DateTime resetOn = new(2026, 9, 8, 7, 6, 5, DateTimeKind.Utc);

    user.ResetPassword(new FakePassword("reset-hash"), resetOn);

    Assert.Equal("reset-hash", user.PasswordHash);
    Assert.Equal(resetOn, user.PasswordChangedOn);
    Assert.IsType<UserPasswordReset>(Assert.Single(user.Changes));
  }

  [Fact(DisplayName = "ChangePassword: it should allow setting a password on a user that had none.")]
  public void Given_NoPassword_When_ChangePassword_Then_HasPassword()
  {
    User user = new UserBuilder().WithUniqueName("guest").Build();
    Assert.False(user.HasPassword);

    user.ChangePassword(new FakePassword("hash"));

    Assert.True(user.HasPassword);
  }
}
