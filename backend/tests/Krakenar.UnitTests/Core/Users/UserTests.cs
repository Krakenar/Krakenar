using Bogus;
using Krakenar.Builders;
using Krakenar.Contracts;
using Krakenar.Contracts.Contacts;
using Krakenar.Core;
using Krakenar.Core.Actors;
using Krakenar.Core.Realms;
using Krakenar.Core.Roles;
using Krakenar.Core.Users.Events;
using Logitar;

namespace Krakenar.Core.Users;

[Trait(Traits.Category, Categories.Unit)]
public class UserTests
{
  private readonly Faker _faker = new();

  [Fact(DisplayName = "It should construct a user from its unique name, realm and identifier.")]
  public void Given_Arguments_When_ctor_Then_User()
  {
    string uniqueName = $"  {_faker.Internet.UserName()}  ";
    Guid id = _faker.Random.Guid();
    Realm realm = new RealmBuilder().WithId(_faker.Random.Guid()).WithUniqueSlug(_faker.Internet.DomainWord()).Build();
    DateTime createdOn = new(2026, 2, 3, 4, 5, 6, DateTimeKind.Utc);
    ActingParty party = new ActingPartyBuilder().WithPrincipal(new ActorDtoBuilder().AsUser().Build()).Build();

    User user = new UserBuilder()
      .WithUniqueName(uniqueName)
      .WithId(id)
      .WithRealm(realm)
      .WithCreatedOn(createdOn)
      .WithParty(party)
      .Build();

    string trimmed = uniqueName.Trim();
    Assert.Equal(trimmed, user.UniqueName);
    Assert.Equal(trimmed.ToUpperInvariant(), user.UniqueNameNormalized);
    Assert.Equal(id, user.Id);
    Assert.Same(realm, user.Realm);
    Assert.Equal(realm.RealmId, user.RealmId);
    Assert.Null(user.AddressStreet);
    Assert.Null(user.EmailAddress);
    Assert.Null(user.EmailAddressNormalized);
    Assert.Null(user.EmailVerifiedBy);
    Assert.Null(user.PhoneNumber);
    Assert.False(user.IsDisabled);
    Assert.Null(user.DisabledBy);
    Assert.Null(user.DisabledOn);
    Assert.Null(user.FirstName);
    Assert.Null(user.FullName);
    Assert.Null(user.Birthdate);
    Assert.Null(user.CustomAttributes);
    Assert.Equal(user.GetEntityId().ToString(), user.EntityId);

    EntityId entity = user.GetEntityId();
    Assert.Equal(User.EntityType, entity.Type);
    Assert.Equal(id, entity.Id);
    Assert.Equal(realm.Id, entity.RealmId);

    UserCreated created = Assert.IsType<UserCreated>(Assert.Single(user.Changes));
    Assert.Equal(realm.Id, created.RealmId);
    Assert.Equal(trimmed, created.UniqueName);
    Assert.Equal(party.Principal.GetActorId(), user.CreatedBy);
  }

  [Fact(DisplayName = "It should generate an identifier when none is supplied.")]
  public void Given_NoId_When_ctor_Then_IdGenerated()
  {
    User user = new UserBuilder().WithUniqueName(_faker.Internet.UserName()).Build();

    Assert.NotEqual(Guid.Empty, user.Id);
    Assert.Null(user.Realm);
    Assert.Null(user.RealmId);
    Assert.Null(user.GetEntityId().RealmId);
  }

  [Fact(DisplayName = "SetUniqueName: it should ignore a value that is unchanged once trimmed.")]
  public void Given_SameUniqueName_When_SetUniqueName_Then_Ignored()
  {
    string uniqueName = _faker.Internet.UserName();
    User user = new UserBuilder().WithUniqueName(uniqueName).Build();
    user.ClearChanges();

    user.SetUniqueName(TestValues.UniqueName($"  {uniqueName}  "));

    Assert.False(user.HasChanges);
    Assert.Equal(uniqueName, user.UniqueName);
    Assert.Equal(uniqueName.ToUpperInvariant(), user.UniqueNameNormalized);
  }

  [Fact(DisplayName = "SetUniqueName: it should change the unique name and its normalized form.")]
  public void Given_NewUniqueName_When_SetUniqueName_Then_Changed()
  {
    User user = new UserBuilder().WithUniqueName("admin").Build();
    user.ClearChanges();

    user.SetUniqueName(TestValues.UniqueName("  Guest  "));

    Assert.Equal("Guest", user.UniqueName);
    Assert.Equal("GUEST", user.UniqueNameNormalized);
    UserUniqueNameChanged changed = Assert.IsType<UserUniqueNameChanged>(Assert.Single(user.Changes));
    Assert.Equal("admin", changed.UniqueName.Old);
    Assert.Equal("Guest", changed.UniqueName.New);
  }

  [Fact(DisplayName = "Update: it should apply the profile and the custom attributes.")]
  public void Given_Changes_When_Update_Then_Applied()
  {
    User user = new UserBuilder().WithUniqueName("admin").Build();
    user.ClearChanges();
    string firstName = _faker.Name.FirstName().Trim();
    string lastName = _faker.Name.LastName().Trim();
    DateTime birthdate = new(1990, 4, 5, 0, 0, 0, DateTimeKind.Unspecified);
    string key = Key();
    string value = $"  {_faker.Commerce.Product()}  ";

    Apply(
      user,
      firstName: new Optional<string>($"  {firstName}  "),
      lastName: new Optional<string>($"  {lastName}  "),
      birthdate: new Optional<DateTime?>(birthdate),
      gender: new Optional<string>("  female  "),
      locale: new Optional<string>("  fr-CA  "),
      timeZone: new Optional<string>("America/Toronto"),
      picture: new Optional<string>("  https://example.com/a.png  "),
      profile: new Optional<string>("  https://example.com/ada  "),
      website: new Optional<string>("  https://example.com  "),
      customAttributes: [new CustomAttributeDto(key, value)]);

    Assert.Equal(firstName, user.FirstName);
    Assert.Equal(lastName, user.LastName);
    Assert.Equal($"{firstName} {lastName}", user.FullName);
    Assert.Equal(birthdate, user.Birthdate);
    Assert.Equal("female", user.Gender);
    Assert.Equal("fr-CA", user.Locale);
    Assert.Equal("America/Toronto", user.TimeZone);
    Assert.Equal("https://example.com/a.png", user.Picture);
    Assert.Equal("https://example.com/ada", user.Profile);
    Assert.Equal("https://example.com", user.Website);
    Assert.Equal(value.Trim(), CustomAttributesHelper.Decode(user.CustomAttributes)[key]);

    UserUpdated updated = Assert.IsType<UserUpdated>(Assert.Single(user.Changes));
    Assert.True(updated.HasChanges);
    Assert.Null(updated.FirstName!.Old);
    Assert.Equal(firstName, updated.FirstName.New);
    Assert.Equal(birthdate, updated.Birthdate!.New);
    Assert.Empty(updated.CustomAttributes!.Old!);
    Assert.Equal(value.Trim(), updated.CustomAttributes.New![key]);
  }

  [Fact(DisplayName = "Update: it should leave an unchanged value out of the event.")]
  public void Given_UnchangedFirstName_When_Update_Then_FirstNameOmitted()
  {
    string firstName = _faker.Name.FirstName().Trim();
    User user = new UserBuilder().WithUniqueName("admin").WithFirstName(firstName).Build();
    user.ClearChanges();
    string lastName = _faker.Name.LastName().Trim();

    Apply(user, firstName: new Optional<string>($"  {firstName}  "), lastName: new Optional<string>(lastName));

    Assert.Equal(firstName, user.FirstName);
    Assert.Equal(lastName, user.LastName);
    UserUpdated updated = Assert.IsType<UserUpdated>(Assert.Single(user.Changes));
    Assert.Null(updated.FirstName);
    Assert.Equal(lastName, updated.LastName!.New);
    Assert.Null(updated.CustomAttributes);
  }

  [Theory(DisplayName = "Update: it should clear a first name that is null or white space.")]
  [InlineData(null)]
  [InlineData("")]
  [InlineData("   ")]
  public void Given_EmptyFirstName_When_Update_Then_Cleared(string? firstName)
  {
    string original = _faker.Name.FirstName().Trim();
    User user = new UserBuilder().WithUniqueName("admin").WithFirstName(original).Build();
    user.ClearChanges();

    Apply(user, firstName: new Optional<string>(firstName));

    Assert.Null(user.FirstName);
    Assert.Null(user.FullName);
    UserUpdated updated = Assert.IsType<UserUpdated>(Assert.Single(user.Changes));
    Assert.Equal(original, updated.FirstName!.Old);
    Assert.Null(updated.FirstName.New);
  }

  [Fact(DisplayName = "Update: it should rebuild the full name from the first, middle and last names.")]
  public void Given_Names_When_Update_Then_FullNameBuilt()
  {
    User user = new UserBuilder().WithUniqueName("admin").Build();
    user.ClearChanges();

    Apply(
      user,
      firstName: new Optional<string>("Ada"),
      middleName: new Optional<string>("Lou"),
      lastName: new Optional<string>("Lovelace"));

    Assert.Equal("Ada Lou Lovelace", user.FullName);
    Assert.StartsWith("Ada Lou Lovelace | ", user.ToString());
  }

  [Fact(DisplayName = "Update: it should clear the full name when every name part is cleared.")]
  public void Given_AllNamesCleared_When_Update_Then_FullNameCleared()
  {
    User user = new UserBuilder()
      .WithUniqueName("admin")
      .WithFirstName("Ada")
      .WithLastName("Lovelace")
      .Build();
    user.ClearChanges();

    Apply(user, firstName: new Optional<string>(null), lastName: new Optional<string>(null));

    Assert.Null(user.FirstName);
    Assert.Null(user.LastName);
    Assert.Null(user.FullName);
    Assert.StartsWith("admin | ", user.ToString());
  }

  [Fact(DisplayName = "Update: it should keep the current values when no change is supplied.")]
  public void Given_NoChange_When_Update_Then_Ignored()
  {
    string key = Key();
    string value = _faker.Random.AlphaNumeric(6);
    User user = new UserBuilder()
      .WithUniqueName("admin")
      .WithFirstName(_faker.Name.FirstName().Trim())
      .WithEmail(new EmailPayload("ada@example.com"))
      .WithCustomAttribute(key, value)
      .Build();
    string? firstName = user.FirstName;
    user.ClearChanges();

    Apply(user);
    Apply(user, firstName: new Optional<string>(firstName), customAttributes: [new CustomAttributeDto(key, value)]);

    Assert.False(user.HasChanges);
    Assert.Equal(firstName, user.FirstName);
    Assert.Equal("ada@example.com", user.EmailAddress);
    Assert.Equal(value, CustomAttributesHelper.Decode(user.CustomAttributes)[key]);
  }

  [Fact(DisplayName = "Update: it should clear a birthdate.")]
  public void Given_NullBirthdate_When_Update_Then_Cleared()
  {
    DateTime birthdate = new(1990, 4, 5);
    User user = new UserBuilder().WithUniqueName("admin").Build();
    Apply(user, birthdate: new Optional<DateTime?>(birthdate));
    user.ClearChanges();

    Apply(user, birthdate: new Optional<DateTime?>(null));

    Assert.Null(user.Birthdate);
    Assert.Equal(birthdate, Assert.IsType<UserUpdated>(Assert.Single(user.Changes)).Birthdate!.Old);
  }

  [Fact(DisplayName = "Update: it should keep the last custom attribute when keys are duplicated.")]
  public void Given_DuplicateCustomAttributeKeys_When_Update_Then_LastValueKept()
  {
    User user = new UserBuilder().WithUniqueName("admin").Build();
    user.ClearChanges();

    Apply(user, customAttributes: [new CustomAttributeDto("key", "one"), new CustomAttributeDto("key", "two")]);

    Assert.Equal("two", CustomAttributesHelper.Decode(user.CustomAttributes)["key"]);
    UserUpdated updated = Assert.IsType<UserUpdated>(Assert.Single(user.Changes));
    IReadOnlyDictionary<string, string> attributes = updated.CustomAttributes!.New!;
    Assert.Single(attributes);
    Assert.Equal("two", attributes["key"]);
  }

  [Fact(DisplayName = "Assign: it should add the role and record its identifier.")]
  public void Given_Role_When_Assign_Then_Assigned()
  {
    ActingParty party = new ActingPartyBuilder().WithPrincipal(new ActorDtoBuilder().AsSystem().Build()).Build();
    User user = new UserBuilder().WithUniqueName("admin").WithParty(party).Build();
    user.ClearChanges();
    Role role = new RoleBuilder().WithUniqueName("editor").WithId(_faker.Random.Guid()).Build();
    DateTime assignedOn = new(2026, 3, 4, 5, 6, 7, DateTimeKind.Local);

    user.Assign(role, assignedOn, party);

    Assert.Same(role, Assert.Single(user.Roles));
    Assert.Equal(party.Principal.GetActorId(), user.UpdatedBy);
    Assert.Equal(assignedOn.AsUniversalTime(), user.UpdatedOn);
    UserRoleAssigned assigned = Assert.IsType<UserRoleAssigned>(Assert.Single(user.Changes));
    Assert.Equal(role.Id, assigned.RoleId);
    Assert.Equal(assignedOn, assigned.OccurredOn);
    Assert.Equal(user.EntityId, assigned.EntityId);
  }

  [Fact(DisplayName = "Assign: it should ignore a role that is already assigned, including another instance with the same identity.")]
  public void Given_SameRole_When_Assign_Then_Ignored()
  {
    Guid id = _faker.Random.Guid();
    Role first = new RoleBuilder().WithUniqueName("editor").WithId(id).Build();
    Role second = new RoleBuilder().WithUniqueName("other").WithId(id).Build();
    User user = new UserBuilder().WithUniqueName("admin").Build();
    user.Assign(first);
    user.ClearChanges();

    user.Assign(first);
    user.Assign(second);

    Assert.False(user.HasChanges);
    Assert.Same(first, Assert.Single(user.Roles));
  }

  [Fact(DisplayName = "Assign: it should reject a role whose realm differs from the user.")]
  public void Given_DifferentRealm_When_Assign_Then_RealmMismatchException()
  {
    Role role = new RoleBuilder().WithUniqueName("editor").WithRealm(new RealmBuilder().Build()).Build();
    User user = new UserBuilder().WithUniqueName("admin").Build();
    user.ClearChanges();

    RealmMismatchException exception = Assert.Throws<RealmMismatchException>(() => user.Assign(role));

    Assert.Null(exception.Data["ExpectedId"]);
    Assert.Equal(role.RealmId, exception.Data["AttemptedId"]);
    Assert.Equal("role", exception.Data["ParamName"]);
    Assert.Equal("The realm was not expected.", exception.Message);
    Assert.Empty(user.Roles);
    Assert.False(user.HasChanges);
  }

  [Fact(DisplayName = "Unassign: it should reject a role whose realm differs from the user.")]
  public void Given_DifferentRealm_When_Unassign_Then_RealmMismatchException()
  {
    Role role = new RoleBuilder().WithUniqueName("editor").WithRealm(new RealmBuilder().Build()).Build();
    User user = new UserBuilder().WithUniqueName("admin").Build();

    RealmMismatchException exception = Assert.Throws<RealmMismatchException>(() => user.Unassign(role));

    Assert.Null(exception.Data["ExpectedId"]);
    Assert.Equal(role.RealmId, exception.Data["AttemptedId"]);
    Assert.Equal("role", exception.Data["ParamName"]);
    Assert.Empty(user.Roles);
  }

  [Fact(DisplayName = "Unassign: it should remove a role matched by its entity identity.")]
  public void Given_AssignedRole_When_Unassign_Then_Removed()
  {
    Guid id = _faker.Random.Guid();
    Role assigned = new RoleBuilder().WithUniqueName("editor").WithId(id).Build();
    Role same = new RoleBuilder().WithUniqueName("renamed").WithId(id).Build();
    Role other = new RoleBuilder().WithUniqueName("guest").Build();
    User user = new UserBuilder().WithUniqueName("admin").Build();
    user.Assign(assigned);
    user.Assign(other);
    user.ClearChanges();
    DateTime unassignedOn = new(2026, 5, 6, 7, 8, 9, DateTimeKind.Utc);

    user.Unassign(same, unassignedOn);

    Assert.Same(other, Assert.Single(user.Roles));
    UserRoleUnassigned unassigned = Assert.IsType<UserRoleUnassigned>(Assert.Single(user.Changes));
    Assert.Equal(id, unassigned.RoleId);
    Assert.Equal(unassignedOn, unassigned.OccurredOn);
    Assert.Equal(unassignedOn, user.UpdatedOn);
  }

  [Fact(DisplayName = "Unassign: it should ignore a role that is not assigned.")]
  public void Given_MissingRole_When_Unassign_Then_Ignored()
  {
    Role role = new RoleBuilder().WithUniqueName("editor").Build();
    User user = new UserBuilder().WithUniqueName("admin").Build();
    user.ClearChanges();

    user.Unassign(role);

    Assert.False(user.HasChanges);
    Assert.Empty(user.Roles);
  }

  [Fact(DisplayName = "Disable: it should disable the user and record who did it.")]
  public void Given_EnabledUser_When_Disable_Then_Disabled()
  {
    ActingParty party = new ActingPartyBuilder()
      .WithPrincipal(new ActorDtoBuilder().AsSystem().Build())
      .WithSubject(new UserDtoBuilder().WithUniqueName(_faker.Internet.UserName()).Build())
      .Build();
    User user = new UserBuilder().WithUniqueName("admin").WithParty(party).Build();
    user.ClearChanges();
    DateTime disabledOn = new(2026, 3, 4, 5, 6, 7, DateTimeKind.Local);
    string subjectId = party.Subject!.GetActorId();

    user.Disable(disabledOn, party);

    Assert.True(user.IsDisabled);
    Assert.Equal(subjectId, user.DisabledBy);
    Assert.Equal(disabledOn.AsUniversalTime(), user.DisabledOn);
    Assert.Equal(DateTimeKind.Utc, user.DisabledOn!.Value.Kind);
    Assert.Equal(subjectId, user.UpdatedBy);
    UserDisabled disabled = Assert.IsType<UserDisabled>(Assert.Single(user.Changes));
    Assert.Equal(disabledOn, disabled.OccurredOn);
    Assert.Equal(2, user.Version);
  }

  [Fact(DisplayName = "Disable: it should ignore a user that is already disabled.")]
  public void Given_DisabledUser_When_Disable_Then_Ignored()
  {
    User user = new UserBuilder().WithUniqueName("admin").Build();
    DateTime disabledOn = new(2026, 1, 2, 3, 4, 5, DateTimeKind.Utc);
    user.Disable(disabledOn);
    user.ClearChanges();

    user.Disable(new DateTime(2026, 8, 9, 10, 11, 12, DateTimeKind.Utc));

    Assert.False(user.HasChanges);
    Assert.True(user.IsDisabled);
    Assert.Equal(disabledOn, user.DisabledOn);
    Assert.Null(user.DisabledBy);
  }

  [Fact(DisplayName = "Enable: it should clear the disabled state.")]
  public void Given_DisabledUser_When_Enable_Then_Enabled()
  {
    ActingParty party = new ActingPartyBuilder().WithPrincipal(new ActorDtoBuilder().AsUser().Build()).Build();
    User user = new UserBuilder().WithUniqueName("admin").Build();
    user.Disable(new DateTime(2026, 1, 2, 3, 4, 5, DateTimeKind.Utc), party);
    user.ClearChanges();
    DateTime enabledOn = new(2026, 2, 3, 4, 5, 6, DateTimeKind.Unspecified);

    user.Enable(enabledOn, party);

    Assert.False(user.IsDisabled);
    Assert.Null(user.DisabledBy);
    Assert.Null(user.DisabledOn);
    Assert.Equal(party.Principal.GetActorId(), user.UpdatedBy);
    UserEnabled enabled = Assert.IsType<UserEnabled>(Assert.Single(user.Changes));
    Assert.Equal(enabledOn, enabled.OccurredOn);
    Assert.Equal(enabledOn.AsUniversalTime(), user.UpdatedOn);
  }

  [Fact(DisplayName = "Enable: it should ignore a user that is already enabled.")]
  public void Given_EnabledUser_When_Enable_Then_Ignored()
  {
    User user = new UserBuilder().WithUniqueName("admin").WithFirstName(_faker.Name.FirstName()).Build();
    string? firstName = user.FirstName;
    user.ClearChanges();

    user.Enable();

    Assert.False(user.HasChanges);
    Assert.False(user.IsDisabled);
    Assert.Equal(firstName, user.FirstName);
  }

  [Fact(DisplayName = "Disable: it should keep the profile when the user is disabled.")]
  public void Given_Profile_When_Disable_Then_ProfileKept()
  {
    string firstName = _faker.Name.FirstName().Trim();
    User user = new UserBuilder().WithUniqueName("admin").WithFirstName(firstName).WithEmail(new EmailPayload("ada@example.com")).Build();
    user.ClearChanges();

    user.Disable();

    Assert.Equal(firstName, user.FirstName);
    Assert.Equal("ada@example.com", user.EmailAddress);
    Assert.True(user.IsDisabled);
  }

  [Fact(DisplayName = "Equals: it should compare the entity identifier.")]
  public void Given_Users_When_Equals_Then_EntityIdCompared()
  {
    Guid id = _faker.Random.Guid();
    User left = new UserBuilder().WithUniqueName("admin").WithId(id).Build();
    User right = new UserBuilder().WithUniqueName("guest").WithId(id).Build();
    User other = new UserBuilder().WithUniqueName("admin").WithId(_faker.Random.Guid()).Build();
    User inRealm = new UserBuilder().WithUniqueName("admin").WithId(id).WithRealm(new RealmBuilder().Build()).Build();

    Assert.Equal(left.EntityId, right.EntityId);
    Assert.Equal(left, right);
    Assert.Equal(left.GetHashCode(), right.GetHashCode());
    Assert.NotEqual(left.EntityId, other.EntityId);
    Assert.NotEqual(left, other);
    Assert.NotEqual(left.EntityId, inRealm.EntityId);
    Assert.NotEqual(left, inRealm);
    Assert.False(left.Equals(null));
    Assert.False(left.Equals(left.UniqueName));
  }

  [Fact(DisplayName = "ToString: it should prefer the full name and include the entity identifier.")]
  public void Given_User_When_ToString_Then_NameAndEntityId()
  {
    User user = new UserBuilder().WithUniqueName("admin").Build();
    Assert.StartsWith("admin | ", user.ToString());
    Assert.EndsWith($"(EntityId={user.EntityId})", user.ToString());

    string firstName = _faker.Name.FirstName().Trim();
    string lastName = _faker.Name.LastName().Trim();
    Apply(user, firstName: new Optional<string>(firstName), lastName: new Optional<string>(lastName));

    Assert.StartsWith($"{firstName} {lastName} | ", user.ToString());
    Assert.EndsWith($"(EntityId={user.EntityId})", user.ToString());
  }

  [Fact(DisplayName = "It should keep an explicit empty identifier.")]
  public void Given_EmptyId_When_ctor_Then_EmptyIdKept()
  {
    User user = new UserBuilder().WithUniqueName("admin").WithId(Guid.Empty).Build();

    Assert.Equal(Guid.Empty, user.Id);
    Assert.Equal(new EntityId(User.EntityType, Guid.Empty).ToString(), user.EntityId);
  }

  [Fact(DisplayName = "It should reject a unique name that is only white space.")]
  public void Given_WhiteSpaceUniqueName_When_ctor_Then_ValidationException()
  {
    FluentValidation.ValidationException exception = Assert.Throws<FluentValidation.ValidationException>(() => TestValues.UniqueName(" \t\r\n "));

    Assert.Contains(exception.Errors, error => error.ErrorCode == "NotEmptyValidator");
  }

  [Fact(DisplayName = "It should normalize the unique name with the invariant culture.")]
  public void Given_TurkishI_When_ctor_Then_InvariantUpper()
  {
    User user = new UserBuilder().WithUniqueName("i").Build();

    Assert.Equal("I", user.UniqueNameNormalized);
  }

  [Fact(DisplayName = "GetEntityId: it should parse the stored entity identifier even when the realm navigation is missing.")]
  public void Given_MissingRealmNavigation_When_GetEntityId_Then_ParsedFromEntityId()
  {
    User user = new UserBuilder().WithUniqueName("admin").Build();
    typeof(User).GetProperty(nameof(User.RealmId))!.SetValue(user, 1);

    EntityId entity = user.GetEntityId();

    Assert.Equal(user.EntityId, entity.ToString());
    Assert.Equal(User.EntityType, entity.Type);
    Assert.Equal(user.Id, entity.Id);
  }

  [Fact(DisplayName = "Equals: it should treat the realm as part of the user identity.")]
  public void Given_SameIdInDifferentRealms_When_Equals_Then_NotEqual()
  {
    Guid id = _faker.Random.Guid();
    User left = new UserBuilder().WithUniqueName("admin").WithId(id).WithRealm(new RealmBuilder().WithId(_faker.Random.Guid()).Build()).Build();
    User right = new UserBuilder().WithUniqueName("admin").WithId(id).WithRealm(new RealmBuilder().WithId(_faker.Random.Guid()).Build()).Build();

    Assert.NotEqual(left.EntityId, right.EntityId);
    Assert.NotEqual(left.GetEntityId(), right.GetEntityId());
    Assert.NotEqual(left, right);
  }

  [Fact(DisplayName = "SetIdentifier: it should trim the key and the value, then record the change.")]
  public void Given_Identifier_When_SetIdentifier_Then_Stored()
  {
    ActingParty party = new ActingPartyBuilder().WithPrincipal(new ActorDtoBuilder().AsSystem().Build()).Build();
    User user = new UserBuilder().WithUniqueName("admin").WithParty(party).Build();
    user.ClearChanges();
    DateTime changedOn = new(2026, 4, 5, 6, 7, 8, DateTimeKind.Utc);

    user.SetIdentifier(TestValues.CustomIdentifier("  Google  ", "  123  "), changedOn, party);

    UserIdentifier identifier = Assert.Single(user.CustomIdentifiers);
    Assert.Equal("Google", identifier.Key);
    Assert.Equal("123", identifier.Value);
    Assert.Same(user, identifier.User);
    UserIdentifierChanged changed = Assert.IsType<UserIdentifierChanged>(Assert.Single(user.Changes));
    Assert.Equal("Google", changed.Key);
    Assert.Null(changed.Value.Old);
    Assert.Equal("123", changed.Value.New);
    Assert.Equal(changedOn, changed.OccurredOn);
    Assert.Equal(party.Principal.GetActorId(), user.UpdatedBy);
  }

  [Fact(DisplayName = "SetIdentifier: it should ignore a value that is unchanged once trimmed.")]
  public void Given_SameIdentifier_When_SetIdentifier_Then_Ignored()
  {
    User user = new UserBuilder().WithUniqueName("admin").Build();
    user.SetIdentifier(TestValues.CustomIdentifier("Google", "123"));
    user.ClearChanges();

    user.SetIdentifier(TestValues.CustomIdentifier("  Google  ", "  123  "));

    Assert.False(user.HasChanges);
    Assert.Equal("123", Assert.Single(user.CustomIdentifiers).Value);
  }

  [Fact(DisplayName = "SetIdentifier: it should replace the value and keep the previous one in the event.")]
  public void Given_NewValue_When_SetIdentifier_Then_Replaced()
  {
    User user = new UserBuilder().WithUniqueName("admin").Build();
    user.SetIdentifier(TestValues.CustomIdentifier("Google", "123"));
    user.ClearChanges();

    user.SetIdentifier(TestValues.CustomIdentifier("Google", "456"));

    Assert.Equal("456", Assert.Single(user.CustomIdentifiers).Value);
    UserIdentifierChanged changed = Assert.IsType<UserIdentifierChanged>(Assert.Single(user.Changes));
    Assert.Equal("123", changed.Value.Old);
    Assert.Equal("456", changed.Value.New);
  }

  [Fact(DisplayName = "SetIdentifier: it should keep keys that differ only by case.")]
  public void Given_KeyCasing_When_SetIdentifier_Then_BothKept()
  {
    User user = new UserBuilder().WithUniqueName("admin").Build();

    user.SetIdentifier(TestValues.CustomIdentifier("Google", "123"));
    user.SetIdentifier(TestValues.CustomIdentifier("google", "456"));

    Assert.Equal(2, user.CustomIdentifiers.Count);
    Assert.Contains(user.CustomIdentifiers, identifier => identifier.Key == "Google" && identifier.Value == "123");
    Assert.Contains(user.CustomIdentifiers, identifier => identifier.Key == "google" && identifier.Value == "456");
  }

  [Fact(DisplayName = "RemoveIdentifier: it should remove only the matching key.")]
  public void Given_SeveralIdentifiers_When_RemoveIdentifier_Then_OnlyTheKeyRemoved()
  {
    User user = new UserBuilder().WithUniqueName("admin").Build();
    user.SetIdentifier(TestValues.CustomIdentifier("Google", "123"));
    user.SetIdentifier(TestValues.CustomIdentifier("GitHub", "456"));
    user.ClearChanges();

    user.RemoveIdentifier(new Identifier("  GitHub  "));

    UserIdentifier remaining = Assert.Single(user.CustomIdentifiers);
    Assert.Equal("Google", remaining.Key);
    Assert.Equal("123", remaining.Value);
    UserIdentifierChanged changed = Assert.IsType<UserIdentifierChanged>(Assert.Single(user.Changes));
    Assert.Equal("GitHub", changed.Key);
    Assert.Equal("456", changed.Value.Old);
    Assert.Null(changed.Value.New);
  }

  [Fact(DisplayName = "RemoveIdentifier: it should ignore a key that is not present.")]
  public void Given_MissingKey_When_RemoveIdentifier_Then_Ignored()
  {
    User user = new UserBuilder().WithUniqueName("admin").Build();
    user.SetIdentifier(TestValues.CustomIdentifier("Google", "123"));
    user.ClearChanges();

    user.RemoveIdentifier(new Identifier("GitHub"));

    Assert.False(user.HasChanges);
    Assert.Equal("Google", Assert.Single(user.CustomIdentifiers).Key);
  }

  [Fact(DisplayName = "UserIdentifier: it should not treat two keys as the same identifier.")]
  public void Given_DifferentKeys_When_Equals_Then_NotEqual()
  {
    User user = new UserBuilder().WithUniqueName("admin").Build();
    user.SetIdentifier(TestValues.CustomIdentifier("Google", "123"));
    user.SetIdentifier(TestValues.CustomIdentifier("GitHub", "456"));
    UserIdentifier google = user.CustomIdentifiers.Single(identifier => identifier.Key == "Google");
    UserIdentifier github = user.CustomIdentifiers.Single(identifier => identifier.Key == "GitHub");

    Assert.NotEqual(google, github);
    Assert.NotEqual(google.GetHashCode(), github.GetHashCode());
  }

  private static void Apply(
    User user,
    Optional<string>? firstName = null,
    Optional<string>? middleName = null,
    Optional<string>? lastName = null,
    Optional<string>? nickname = null,
    Optional<DateTime?>? birthdate = null,
    Optional<string>? gender = null,
    Optional<string>? locale = null,
    Optional<string>? timeZone = null,
    Optional<string>? picture = null,
    Optional<string>? profile = null,
    Optional<string>? website = null,
    IEnumerable<CustomAttributeDto>? customAttributes = null)
  {
    user.Update(
      firstName is null ? null : new Optional<PersonName>(PersonName.TryCreate(firstName.Value)),
      middleName is null ? null : new Optional<PersonName>(PersonName.TryCreate(middleName.Value)),
      lastName is null ? null : new Optional<PersonName>(PersonName.TryCreate(lastName.Value)),
      nickname is null ? null : new Optional<PersonName>(PersonName.TryCreate(nickname.Value)),
      birthdate is null ? null : new Optional<Birthdate>(Birthdate.TryCreate(birthdate.Value)),
      gender is null ? null : new Optional<Gender>(Gender.TryCreate(gender.Value)),
      locale is null ? null : new Optional<Krakenar.Core.Localization.Locale>(Krakenar.Core.Localization.Locale.TryCreate(locale.Value)),
      timeZone is null ? null : new Optional<Krakenar.Core.Localization.TimeZone>(Krakenar.Core.Localization.TimeZone.TryCreate(timeZone.Value)),
      picture is null ? null : new Optional<Url>(Url.TryCreate(picture.Value)),
      profile is null ? null : new Optional<Url>(Url.TryCreate(profile.Value)),
      website is null ? null : new Optional<Url>(Url.TryCreate(website.Value)),
      customAttributes?.ToValueObjects());
  }

  private string Key() => _faker.Random.String2(8, "abcdefghijklmnopqrstuvwxyz");
}
