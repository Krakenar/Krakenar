using Krakenar.Builders;
using Krakenar.Core.Realms;
using Krakenar.Core.Roles;
using Krakenar.Core.Users.Events;

namespace Krakenar.Core.Users;

[Trait(Traits.Category, Categories.Unit)]
public class UserTests
{
  [Fact(DisplayName = "Constructor: it should create a user and raise UserCreated.")]
  public void Given_ValidArguments_When_Constructed_Then_UserCreated()
  {
    DateTime createdOn = new(2026, 12, 9, 12, 0, 0, DateTimeKind.Utc);
    User user = new UserBuilder().WithUniqueName("ada").WithCreatedOn(createdOn).Build();

    Assert.Equal("ada", user.UniqueName.Value);
    Assert.False(user.HasPassword);
    Assert.False(user.IsDisabled);
    Assert.False(user.IsDeleted);
    Assert.Equal(1, user.Version);
    Assert.Equal(createdOn, user.CreatedOn);
    Assert.Equal(createdOn, user.UpdatedOn);

    UserCreated @event = Assert.IsType<UserCreated>(Assert.Single(user.Changes));
    Assert.Equal("ada", @event.UniqueName.Value);
  }

  [Fact(DisplayName = "Delete: it should delete the user and raise UserDeleted.")]
  public void Given_NotDeleted_When_Delete_Then_Deleted()
  {
    User user = new UserBuilder().WithUniqueName("ada").Build();
    user.ClearChanges();

    user.Delete();

    Assert.True(user.IsDeleted);
    Assert.IsType<UserDeleted>(Assert.Single(user.Changes));
  }

  [Fact(DisplayName = "Disable & Enable: it should toggle IsDisabled and be idempotent.")]
  public void Given_User_When_DisableAndEnable_Then_Toggled()
  {
    User user = new UserBuilder().WithUniqueName("ada").Build();
    user.ClearChanges();

    user.Enable();
    Assert.Empty(user.Changes);

    user.Disable();
    Assert.True(user.IsDisabled);
    Assert.IsType<UserDisabled>(Assert.Single(user.Changes));

    user.ClearChanges();
    user.Disable();
    Assert.Empty(user.Changes);

    user.Enable();
    Assert.False(user.IsDisabled);
    Assert.IsType<UserEnabled>(Assert.Single(user.Changes));
  }

  [Fact(DisplayName = "Assign & Unassign: it should manage roles and reject realm mismatches.")]
  public void Given_Roles_When_AssignAndUnassign_Then_Managed()
  {
    Realm realm = new RealmBuilder().Build();
    Realm otherRealm = new RealmBuilder().Build();
    User user = new UserBuilder().WithUniqueName("ada").WithRealm(realm).Build();
    Role sameRealmRole = new RoleBuilder().WithUniqueName("editor").WithRealm(realm).Build();
    Role otherRealmRole = new RoleBuilder().WithUniqueName("other").WithRealm(otherRealm).Build();
    user.ClearChanges();

    user.Assign(sameRealmRole);
    Assert.True(user.HasRole(sameRealmRole));
    Assert.IsType<UserRoleAssigned>(Assert.Single(user.Changes));

    Assert.Throws<RealmMismatchException>(() => user.Assign(otherRealmRole));

    user.ClearChanges();
    user.Unassign(sameRealmRole);
    Assert.False(user.HasRole(sameRealmRole));
    Assert.IsType<UserRoleUnassigned>(Assert.Single(user.Changes));
  }

  [Fact(DisplayName = "SetIdentifier & RemoveIdentifier: it should manage custom identifiers.")]
  public void Given_Identifiers_When_SetAndRemove_Then_Managed()
  {
    User user = new UserBuilder().WithUniqueName("ada").Build();
    user.ClearChanges();
    Identifier key = new("Google");
    CustomIdentifierValue value = new("12345");

    user.SetIdentifier(key, value);
    Assert.Equal(value, user.CustomIdentifiers[key]);
    Assert.IsType<UserIdentifierChanged>(Assert.Single(user.Changes));

    user.ClearChanges();
    user.RemoveIdentifier(key);
    Assert.Empty(user.CustomIdentifiers);
    Assert.IsType<UserIdentifierRemoved>(Assert.Single(user.Changes));
  }

  [Fact(DisplayName = "SetUniqueName: it should update the unique name and ignore equal values.")]
  public void Given_UniqueName_When_SetUniqueName_Then_Updated()
  {
    User user = new UserBuilder().WithUniqueName("ada").Build();
    user.ClearChanges();

    user.SetUniqueName(TestValues.UniqueName("ada"));
    Assert.Empty(user.Changes);

    user.SetUniqueName(TestValues.UniqueName("grace"));
    Assert.Equal("grace", user.UniqueName.Value);
    Assert.IsType<UserUniqueNameChanged>(Assert.Single(user.Changes));
  }
}
