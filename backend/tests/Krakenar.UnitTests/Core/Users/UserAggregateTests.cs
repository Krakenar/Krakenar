using Krakenar.Builders;
using Krakenar.Core.Passwords;
using Krakenar.Core.Users.Events;

namespace Krakenar.Core.Users;

[Trait(Traits.Category, Categories.Unit)]
public class UserAggregateTests
{
  [Fact(DisplayName = "Constructor: it should create a user without a password and raise UserCreated2.")]
  public void Given_NoPassword_When_Constructed_Then_UserCreated()
  {
    UniqueName uniqueName = TestValues.UniqueName("ada");
    DateTime createdOn = new(2026, 12, 9, 12, 0, 0, DateTimeKind.Utc);

    UserAggregate user = new(UserId.NewId(realmId: null), uniqueName, password: null, createdOn);

    Assert.Equal(uniqueName, user.UniqueName);
    Assert.False(user.HasPassword);
    Assert.False(user.IsDisabled);
    Assert.False(user.IsDeleted);
    Assert.Equal(1, user.Version);
    Assert.Equal(createdOn, user.CreatedOn);
    Assert.Equal(createdOn, user.UpdatedOn);

    UserCreated2 @event = Assert.IsType<UserCreated2>(Assert.Single(user.Changes));
    Assert.Equal(uniqueName, @event.UniqueName);
    Assert.Null(@event.PasswordHash);
  }

  [Fact(DisplayName = "Constructor: it should create a user with a password and raise UserCreated2.")]
  public void Given_Password_When_Constructed_Then_HasPassword()
  {
    UniqueName uniqueName = TestValues.UniqueName("ada");
    Password password = new FakePassword("initial-hash");

    UserAggregate user = new(UserId.NewId(realmId: null), uniqueName, password);

    Assert.Equal(uniqueName, user.UniqueName);
    Assert.True(user.HasPassword);

    UserCreated2 @event = Assert.IsType<UserCreated2>(Assert.Single(user.Changes));
    Assert.Equal("initial-hash", @event.PasswordHash);
  }

  [Fact(DisplayName = "Delete: it should delete the user and raise UserDeleted.")]
  public void Given_NotDeleted_When_Delete_Then_Deleted()
  {
    UserAggregate user = new(UserId.NewId(realmId: null), TestValues.UniqueName("ada"));
    user.ClearChanges();
    DateTime deletedOn = new(2026, 12, 9, 13, 0, 0, DateTimeKind.Utc);

    user.Delete(deletedOn);

    Assert.True(user.IsDeleted);
    Assert.Equal(2, user.Version);
    Assert.Equal(deletedOn, user.UpdatedOn);
    Assert.IsType<UserDeleted>(Assert.Single(user.Changes));
  }

  [Fact(DisplayName = "Delete: it should be a no-op when the user is already deleted.")]
  public void Given_AlreadyDeleted_When_Delete_Then_NoChanges()
  {
    UserAggregate user = new(UserId.NewId(realmId: null), TestValues.UniqueName("ada"));
    user.Delete();
    user.ClearChanges();

    user.Delete();

    Assert.True(user.IsDeleted);
    Assert.Equal(2, user.Version);
    Assert.Empty(user.Changes);
  }

  [Fact(DisplayName = "Disable: it should disable the user and raise UserDisabled2.")]
  public void Given_EnabledUser_When_Disable_Then_Disabled()
  {
    UserAggregate user = new(UserId.NewId(realmId: null), TestValues.UniqueName("ada"));
    user.ClearChanges();
    DateTime disabledOn = new(2026, 12, 9, 14, 0, 0, DateTimeKind.Utc);

    user.Disable(disabledOn);

    Assert.True(user.IsDisabled);
    Assert.Equal(2, user.Version);
    Assert.Equal(disabledOn, user.UpdatedOn);
    Assert.IsType<UserDisabled2>(Assert.Single(user.Changes));
  }

  [Fact(DisplayName = "Disable: it should be a no-op when the user is already disabled.")]
  public void Given_AlreadyDisabled_When_Disable_Then_NoChanges()
  {
    UserAggregate user = new(UserId.NewId(realmId: null), TestValues.UniqueName("ada"));
    user.Disable();
    user.ClearChanges();

    user.Disable();

    Assert.True(user.IsDisabled);
    Assert.Equal(2, user.Version);
    Assert.Empty(user.Changes);
  }

  [Fact(DisplayName = "Enable: it should enable a disabled user and raise UserEnabled2.")]
  public void Given_DisabledUser_When_Enable_Then_Enabled()
  {
    UserAggregate user = new(UserId.NewId(realmId: null), TestValues.UniqueName("ada"));
    user.Disable();
    user.ClearChanges();
    DateTime enabledOn = new(2026, 12, 9, 15, 0, 0, DateTimeKind.Utc);

    user.Enable(enabledOn);

    Assert.False(user.IsDisabled);
    Assert.Equal(3, user.Version);
    Assert.Equal(enabledOn, user.UpdatedOn);
    Assert.IsType<UserEnabled2>(Assert.Single(user.Changes));
  }

  [Fact(DisplayName = "Enable: it should be a no-op when the user is already enabled.")]
  public void Given_AlreadyEnabled_When_Enable_Then_NoChanges()
  {
    UserAggregate user = new(UserId.NewId(realmId: null), TestValues.UniqueName("ada"));
    user.ClearChanges();

    user.Enable();

    Assert.False(user.IsDisabled);
    Assert.Equal(1, user.Version);
    Assert.Empty(user.Changes);
  }

  [Fact(DisplayName = "SetPassword: it should set the password and raise UserPasswordSet.")]
  public void Given_NoPassword_When_SetPassword_Then_PasswordSet()
  {
    UserAggregate user = new(UserId.NewId(realmId: null), TestValues.UniqueName("ada"));
    user.ClearChanges();
    Password password = new FakePassword("set-hash");

    user.SetPassword(password);

    Assert.True(user.HasPassword);
    Assert.Equal(2, user.Version);
    UserPasswordSet @event = Assert.IsType<UserPasswordSet>(Assert.Single(user.Changes));
    Assert.Equal("set-hash", @event.PasswordHash);
  }

  [Fact(DisplayName = "SetPassword: it should be a no-op when the password is unchanged.")]
  public void Given_SamePassword_When_SetPassword_Then_NoChanges()
  {
    Password password = new FakePassword("same-hash");
    UserAggregate user = new(UserId.NewId(realmId: null), TestValues.UniqueName("ada"), password);
    user.ClearChanges();

    user.SetPassword(password);

    Assert.Equal(1, user.Version);
    Assert.Empty(user.Changes);
  }

  [Fact(DisplayName = "ChangePassword: it should update the password and raise UserPasswordChanged2.")]
  public void Given_Password_When_ChangePassword_Then_PasswordChanged()
  {
    UserAggregate user = new(UserId.NewId(realmId: null), TestValues.UniqueName("ada"), new FakePassword("old-hash"));
    user.ClearChanges();
    Password nextPassword = new FakePassword("new-hash");

    user.ChangePassword(nextPassword);

    Assert.True(user.HasPassword);
    Assert.Equal(2, user.Version);
    UserPasswordChanged2 @event = Assert.IsType<UserPasswordChanged2>(Assert.Single(user.Changes));
    Assert.Equal("new-hash", @event.PasswordHash);
  }

  [Fact(DisplayName = "ChangePassword: it should throw UserIsDisabledException when the user is disabled.")]
  public void Given_DisabledUser_When_ChangePassword_Then_UserIsDisabledException()
  {
    UserAggregate user = new(UserId.NewId(realmId: null), TestValues.UniqueName("ada"), new FakePassword("old-hash"));
    user.Disable();
    user.ClearChanges();

    Assert.Throws<UserIsDisabledException>(() => user.ChangePassword(new FakePassword("new-hash")));
    Assert.Empty(user.Changes);
  }

  [Fact(DisplayName = "ChangePassword: it should throw UserHasNoPasswordException when the user has no password.")]
  public void Given_NoPassword_When_ChangePassword_Then_UserHasNoPasswordException()
  {
    UserAggregate user = new(UserId.NewId(realmId: null), TestValues.UniqueName("ada"));
    user.ClearChanges();

    Assert.Throws<UserHasNoPasswordException>(() => user.ChangePassword(new FakePassword("new-hash")));
    Assert.Empty(user.Changes);
  }

  [Fact(DisplayName = "ChangePassword: it should be a no-op when the password is unchanged.")]
  public void Given_SamePassword_When_ChangePassword_Then_NoChanges()
  {
    Password password = new FakePassword("same-hash");
    UserAggregate user = new(UserId.NewId(realmId: null), TestValues.UniqueName("ada"), password);
    user.ClearChanges();

    user.ChangePassword(password);

    Assert.Equal(1, user.Version);
    Assert.Empty(user.Changes);
  }

  [Fact(DisplayName = "ResetPassword: it should reset the password and raise UserPasswordReset2.")]
  public void Given_Password_When_ResetPassword_Then_PasswordReset()
  {
    UserAggregate user = new(UserId.NewId(realmId: null), TestValues.UniqueName("ada"), new FakePassword("old-hash"));
    user.ClearChanges();
    Password resetPassword = new FakePassword("reset-hash");

    user.ResetPassword(resetPassword);

    Assert.True(user.HasPassword);
    Assert.Equal(2, user.Version);
    UserPasswordReset2 @event = Assert.IsType<UserPasswordReset2>(Assert.Single(user.Changes));
    Assert.Equal("reset-hash", @event.PasswordHash);
  }

  [Fact(DisplayName = "ResetPassword: it should throw UserIsDisabledException when the user is disabled.")]
  public void Given_DisabledUser_When_ResetPassword_Then_UserIsDisabledException()
  {
    UserAggregate user = new(UserId.NewId(realmId: null), TestValues.UniqueName("ada"), new FakePassword("old-hash"));
    user.Disable();
    user.ClearChanges();

    Assert.Throws<UserIsDisabledException>(() => user.ResetPassword(new FakePassword("reset-hash")));
    Assert.Empty(user.Changes);
  }

  [Fact(DisplayName = "ResetPassword: it should be a no-op when the password is unchanged.")]
  public void Given_SamePassword_When_ResetPassword_Then_NoChanges()
  {
    Password password = new FakePassword("same-hash");
    UserAggregate user = new(UserId.NewId(realmId: null), TestValues.UniqueName("ada"), password);
    user.ClearChanges();

    user.ResetPassword(password);

    Assert.Equal(1, user.Version);
    Assert.Empty(user.Changes);
  }

  [Fact(DisplayName = "RemovePassword: it should remove the password and raise UserPasswordRemoved.")]
  public void Given_Password_When_RemovePassword_Then_PasswordRemoved()
  {
    UserAggregate user = new(UserId.NewId(realmId: null), TestValues.UniqueName("ada"), new FakePassword("old-hash"));
    user.ClearChanges();

    user.RemovePassword();

    Assert.False(user.HasPassword);
    Assert.Equal(2, user.Version);
    Assert.IsType<UserPasswordRemoved>(Assert.Single(user.Changes));
  }

  [Fact(DisplayName = "RemovePassword: it should be a no-op when the user has no password.")]
  public void Given_NoPassword_When_RemovePassword_Then_NoChanges()
  {
    UserAggregate user = new(UserId.NewId(realmId: null), TestValues.UniqueName("ada"));
    user.ClearChanges();

    user.RemovePassword();

    Assert.False(user.HasPassword);
    Assert.Equal(1, user.Version);
    Assert.Empty(user.Changes);
  }

  [Fact(DisplayName = "SetUniqueName: it should update the unique name and raise UserUniqueNameChanged2.")]
  public void Given_DifferentUniqueName_When_SetUniqueName_Then_Updated()
  {
    UserAggregate user = new(UserId.NewId(realmId: null), TestValues.UniqueName("ada"));
    user.ClearChanges();
    UniqueName nextName = TestValues.UniqueName("grace");

    user.SetUniqueName(nextName);

    Assert.Equal(nextName, user.UniqueName);
    Assert.Equal(2, user.Version);
    UserUniqueNameChanged2 @event = Assert.IsType<UserUniqueNameChanged2>(Assert.Single(user.Changes));
    Assert.Equal(nextName, @event.UniqueName);
  }

  [Fact(DisplayName = "SetUniqueName: it should not raise an event when the unique name is equal.")]
  public void Given_EqualUniqueName_When_SetUniqueName_Then_NoChanges()
  {
    UserAggregate user = new(UserId.NewId(realmId: null), TestValues.UniqueName("ada"));
    user.ClearChanges();

    user.SetUniqueName(TestValues.UniqueName("ada"));

    Assert.Equal(1, user.Version);
    Assert.Empty(user.Changes);
  }

  [Fact(DisplayName = "ToString: it should include the unique name and type name.")]
  public void Given_User_When_ToString_Then_FormattedString()
  {
    UserAggregate user = new(UserId.NewId(realmId: null), TestValues.UniqueName("ada"));

    string result = user.ToString();

    Assert.StartsWith("ada | ", result);
    Assert.Contains(typeof(UserAggregate).FullName!, result);
  }
}
