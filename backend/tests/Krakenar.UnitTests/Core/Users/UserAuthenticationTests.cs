using Krakenar.Builders;
using Krakenar.Core.Passwords;
using Krakenar.Core.Users.Events;

namespace Krakenar.Core.Users;

[Trait(Traits.Category, Categories.Unit)]
public class UserAuthenticationTests
{
  [Fact(DisplayName = "SetPassword: it should set the password and raise UserPasswordSet.")]
  public void Given_NoPassword_When_SetPassword_Then_PasswordSet()
  {
    User user = new UserBuilder().WithUniqueName("ada").Build();
    user.ClearChanges();
    Password password = new FakePassword("set-hash");

    user.SetPassword(password);

    Assert.True(user.HasPassword);
    Assert.Equal("set-hash", user.PasswordHash);
    UserPasswordSet @event = Assert.IsType<UserPasswordSet>(Assert.Single(user.Changes));
    Assert.Equal("set-hash", @event.PasswordHash);
  }

  [Fact(DisplayName = "ChangePassword: it should update the password and raise UserPasswordChanged.")]
  public void Given_Password_When_ChangePassword_Then_PasswordChanged()
  {
    User user = new(UserId.NewId(realmId: null), TestValues.UniqueName("ada"), new FakePassword("old-hash"));
    user.ClearChanges();

    user.ChangePassword(new FakePassword("new-hash"));

    Assert.Equal("new-hash", user.PasswordHash);
    UserPasswordChanged @event = Assert.IsType<UserPasswordChanged>(Assert.Single(user.Changes));
    Assert.Equal("new-hash", @event.PasswordHash);
  }

  [Fact(DisplayName = "ChangePassword: it should throw UserIsDisabledException when the user is disabled.")]
  public void Given_DisabledUser_When_ChangePassword_Then_UserIsDisabledException()
  {
    User user = new(UserId.NewId(realmId: null), TestValues.UniqueName("ada"), new FakePassword("old-hash"));
    user.Disable();
    user.ClearChanges();

    Assert.Throws<UserIsDisabledException>(() => user.ChangePassword(new FakePassword("new-hash")));
  }

  [Fact(DisplayName = "ChangePassword: it should throw UserHasNoPasswordException when the user has no password.")]
  public void Given_NoPassword_When_ChangePassword_Then_UserHasNoPasswordException()
  {
    User user = new UserBuilder().WithUniqueName("ada").Build();

    Assert.Throws<UserHasNoPasswordException>(() => user.ChangePassword(new FakePassword("new-hash")));
  }

  [Fact(DisplayName = "ResetPassword: it should reset the password and raise UserPasswordReset.")]
  public void Given_Password_When_ResetPassword_Then_PasswordReset()
  {
    User user = new(UserId.NewId(realmId: null), TestValues.UniqueName("ada"), new FakePassword("old-hash"));
    user.ClearChanges();

    user.ResetPassword(new FakePassword("reset-hash"));

    Assert.Equal("reset-hash", user.PasswordHash);
    UserPasswordReset @event = Assert.IsType<UserPasswordReset>(Assert.Single(user.Changes));
    Assert.Equal("reset-hash", @event.PasswordHash);
  }

  [Fact(DisplayName = "ResetPassword: it should throw UserIsDisabledException when the user is disabled.")]
  public void Given_DisabledUser_When_ResetPassword_Then_UserIsDisabledException()
  {
    User user = new(UserId.NewId(realmId: null), TestValues.UniqueName("ada"), new FakePassword("old-hash"));
    user.Disable();

    Assert.Throws<UserIsDisabledException>(() => user.ResetPassword(new FakePassword("reset-hash")));
  }

  [Fact(DisplayName = "RemovePassword: it should remove the password and raise UserPasswordRemoved.")]
  public void Given_Password_When_RemovePassword_Then_PasswordRemoved()
  {
    User user = new(UserId.NewId(realmId: null), TestValues.UniqueName("ada"), new FakePassword("old-hash"));
    user.ClearChanges();

    user.RemovePassword();

    Assert.False(user.HasPassword);
    Assert.Null(user.PasswordHash);
    Assert.IsType<UserPasswordRemoved>(Assert.Single(user.Changes));
  }
}
