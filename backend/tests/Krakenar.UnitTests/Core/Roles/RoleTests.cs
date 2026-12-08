using Bogus;
using Krakenar.Builders;
using Krakenar.Contracts;
using Krakenar.Core;
using Krakenar.Core.Actors;
using Krakenar.Core.Realms;
using Krakenar.Core.Roles.Events;

namespace Krakenar.Core.Roles;

[Trait(Traits.Category, Categories.Unit)]
public class RoleTests
{
  private readonly Faker _faker = new();

  [Fact(DisplayName = "It should construct a role from its unique name, realm and identifier.")]
  public void Given_Arguments_When_ctor_Then_Role()
  {
    string uniqueName = $"  {_faker.Internet.UserName()}  ";
    Guid id = _faker.Random.Guid();
    Realm realm = new RealmBuilder().WithId(_faker.Random.Guid()).WithUniqueSlug(_faker.Internet.DomainWord()).Build();
    DateTime createdOn = new(2026, 2, 3, 4, 5, 6, DateTimeKind.Utc);
    ActingParty party = new ActingPartyBuilder().WithPrincipal(new ActorDtoBuilder().AsUser().Build()).Build();

    Role role = new RoleBuilder()
      .WithUniqueName(uniqueName)
      .WithId(id)
      .WithRealm(realm)
      .WithCreatedOn(createdOn)
      .WithParty(party)
      .Build();

    string trimmed = uniqueName.Trim();
    Assert.Equal(trimmed, role.UniqueName);
    Assert.Equal(trimmed.ToUpperInvariant(), role.UniqueNameNormalized);
    Assert.Equal(id, role.Id);
    Assert.Same(realm, role.Realm);
    Assert.Equal(realm.RealmId, role.RealmId);
    Assert.Null(role.DisplayName);
    Assert.Null(role.Description);
    Assert.Null(role.CustomAttributes);
    Assert.Equal(role.GetEntityId().ToString(), role.EntityId);

    EntityId entity = role.GetEntityId();
    Assert.Equal(Role.EntityType, entity.Type);
    Assert.Equal(id, entity.Id);
    Assert.Equal(realm.Id, entity.RealmId);

    RoleCreated created = Assert.IsType<RoleCreated>(Assert.Single(role.Changes));
    Assert.Equal(realm.Id, created.RealmId);
    Assert.Equal(trimmed, created.UniqueName);
  }

  [Fact(DisplayName = "It should generate an identifier when none is supplied.")]
  public void Given_NoId_When_ctor_Then_IdGenerated()
  {
    Role role = new RoleBuilder().WithUniqueName(_faker.Internet.UserName()).Build();

    Assert.NotEqual(Guid.Empty, role.Id);
    Assert.Null(role.Realm);
    Assert.Null(role.RealmId);
    Assert.Null(role.GetEntityId().RealmId);
  }

  [Fact(DisplayName = "SetUniqueName: it should ignore a value that is unchanged once trimmed.")]
  public void Given_SameUniqueName_When_SetUniqueName_Then_Ignored()
  {
    string uniqueName = _faker.Internet.UserName();
    Role role = new RoleBuilder().WithUniqueName(uniqueName).Build();
    role.ClearChanges();

    role.SetUniqueName(TestValues.UniqueName($"  {uniqueName}  "));

    Assert.False(role.HasChanges);
    Assert.Equal(uniqueName, role.UniqueName);
    Assert.Equal(uniqueName.ToUpperInvariant(), role.UniqueNameNormalized);
  }

  [Fact(DisplayName = "SetUniqueName: it should change the unique name and its normalized form.")]
  public void Given_NewUniqueName_When_SetUniqueName_Then_Changed()
  {
    string original = "admin";
    Role role = new RoleBuilder().WithUniqueName(original).Build();
    role.ClearChanges();

    role.SetUniqueName(TestValues.UniqueName("  Guest  "));

    Assert.Equal("Guest", role.UniqueName);
    Assert.Equal("GUEST", role.UniqueNameNormalized);
    RoleUniqueNameChanged changed = Assert.IsType<RoleUniqueNameChanged>(Assert.Single(role.Changes));
    Assert.Equal(original, changed.UniqueName.Old);
    Assert.Equal("Guest", changed.UniqueName.New);
  }

  [Fact(DisplayName = "Update: it should apply display name, description and custom attributes.")]
  public void Given_Changes_When_Update_Then_Applied()
  {
    Role role = new RoleBuilder().WithUniqueName("admin").Build();
    role.ClearChanges();
    string displayName = _faker.Commerce.Department().Trim();
    string description = _faker.Lorem.Sentence().Trim();
    string key = Key();
    string value = $"  {_faker.Commerce.Product()}  ";

    Apply(role, 
      new Optional<string>($"  {displayName}  "),
      new Optional<string>($"  {description}  "),
      [new CustomAttributeDto(key, value)]);

    Assert.Equal(displayName, role.DisplayName);
    Assert.Equal(description, role.Description);
    Assert.Equal(value.Trim(), CustomAttributesHelper.Decode(role.CustomAttributes)[key]);

    RoleUpdated updated = Assert.IsType<RoleUpdated>(Assert.Single(role.Changes));
    Assert.True(updated.HasChanges);
    Assert.Null(updated.DisplayName!.Old);
    Assert.Equal(displayName, updated.DisplayName.New);
    Assert.Null(updated.Description!.Old);
    Assert.Equal(description, updated.Description.New);
    Assert.Empty(updated.CustomAttributes!.Old!);
    Assert.Equal(value.Trim(), updated.CustomAttributes.New![key]);
  }

  [Fact(DisplayName = "Update: it should leave an unchanged value out of the event.")]
  public void Given_UnchangedDisplayName_When_Update_Then_DisplayNameOmitted()
  {
    string displayName = _faker.Name.JobTitle().Trim();
    Role role = new RoleBuilder().WithUniqueName("admin").WithDisplayName(displayName).Build();
    role.ClearChanges();
    string description = _faker.Lorem.Sentence().Trim();

    Apply(role, new Optional<string>($"  {displayName}  "), new Optional<string>(description), customAttributes: null);

    Assert.Equal(displayName, role.DisplayName);
    Assert.Equal(description, role.Description);
    RoleUpdated updated = Assert.IsType<RoleUpdated>(Assert.Single(role.Changes));
    Assert.Null(updated.DisplayName);
    Assert.Equal(description, updated.Description!.New);
    Assert.Null(updated.CustomAttributes);
  }

  [Theory(DisplayName = "Update: it should clear a display name that is null or white space.")]
  [InlineData(null)]
  [InlineData("")]
  [InlineData("   ")]
  public void Given_EmptyDisplayName_When_Update_Then_Cleared(string? displayName)
  {
    string original = _faker.Commerce.Department().Trim();
    Role role = new RoleBuilder().WithUniqueName("admin").WithDisplayName(original).Build();
    role.ClearChanges();

    Apply(role, new Optional<string>(displayName), description: null, customAttributes: null);

    Assert.Null(role.DisplayName);
    RoleUpdated updated = Assert.IsType<RoleUpdated>(Assert.Single(role.Changes));
    Assert.Equal(original, updated.DisplayName!.Old);
    Assert.Null(updated.DisplayName.New);
  }

  [Fact(DisplayName = "Update: it should keep the current values when no change is supplied.")]
  public void Given_NoChange_When_Update_Then_Ignored()
  {
    string key = Key();
    string value = _faker.Random.AlphaNumeric(6);
    Role role = new RoleBuilder()
      .WithUniqueName("admin")
      .WithDisplayName(_faker.Commerce.Department().Trim())
      .WithDescription(_faker.Lorem.Sentence().Trim())
      .WithCustomAttribute(key, value)
      .Build();
    string? displayName = role.DisplayName;
    string? description = role.Description;
    role.ClearChanges();

    Apply(role, null, null, null);
    Apply(role, new Optional<string>(displayName), new Optional<string>(description), [new CustomAttributeDto(key, value)]);

    Assert.False(role.HasChanges);
    Assert.Equal(displayName, role.DisplayName);
    Assert.Equal(description, role.Description);
    Assert.Equal(value, CustomAttributesHelper.Decode(role.CustomAttributes)[key]);
  }

  [Fact(DisplayName = "Update: it should replace custom attributes without trimming their values.")]
  public void Given_CustomAttributes_When_Update_Then_Replaced()
  {
    Role role = new RoleBuilder().WithUniqueName("admin").WithCustomAttribute(Key(), _faker.Lorem.Word()).Build();
    role.ClearChanges();
    string firstKey = Key();
    string secondKey = Key();
    string firstValue = _faker.Random.AlphaNumeric(4);
    string secondValue = _faker.Random.AlphaNumeric(4);

    Apply(role, null, null, [new CustomAttributeDto(firstKey, firstValue), new CustomAttributeDto(secondKey, secondValue)]);
    role.ClearChanges();
    Apply(role, null, null, [new CustomAttributeDto(secondKey, secondValue), new CustomAttributeDto(firstKey, firstValue)]);
    Assert.False(role.HasChanges);

    Apply(role, null, null, []);
    Assert.Null(role.CustomAttributes);
    Assert.Empty(Assert.IsType<RoleUpdated>(Assert.Single(role.Changes)).CustomAttributes!.New!);
  }

  [Fact(DisplayName = "Equals: it should compare the stream identifier.")]
  public void Given_Roles_When_Equals_Then_Compared()
  {
    Guid id = _faker.Random.Guid();
    Role left = new RoleBuilder().WithUniqueName("admin").WithId(id).Build();
    Role right = new RoleBuilder().WithUniqueName("guest").WithId(id).Build();
    Role other = new RoleBuilder().WithUniqueName("admin").WithId(_faker.Random.Guid()).Build();
    Role inRealm = new RoleBuilder().WithUniqueName("admin").WithId(id).WithRealm(new RealmBuilder().Build()).Build();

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

  [Fact(DisplayName = "ToString: it should prefer the display name and include the entity identifier.")]
  public void Given_Role_When_ToString_Then_NameAndEntityId()
  {
    Role role = new RoleBuilder().WithUniqueName("admin").Build();
    Assert.StartsWith("admin | ", role.ToString());
    Assert.EndsWith($"(EntityId={role.EntityId})", role.ToString());

    string displayName = _faker.Commerce.Department().Trim();
    Apply(role, new Optional<string>(displayName), null, null);
    Assert.StartsWith($"{displayName} | ", role.ToString());
    Assert.EndsWith($"(EntityId={role.EntityId})", role.ToString());
  }

  [Fact(DisplayName = "It should keep an explicit empty identifier.")]
  public void Given_EmptyId_When_ctor_Then_EmptyIdKept()
  {
    Role role = new RoleBuilder().WithUniqueName("admin").WithId(Guid.Empty).Build();

    Assert.Equal(Guid.Empty, role.Id);
    Assert.Equal(new EntityId(Role.EntityType, Guid.Empty).ToString(), role.EntityId);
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
    Role role = new RoleBuilder().WithUniqueName("i").Build();

    Assert.Equal("I", role.UniqueNameNormalized);
  }

  [Fact(DisplayName = "SetUniqueName: it should ignore surrounding white space, including tabs and new lines.")]
  public void Given_SurroundingWhiteSpace_When_SetUniqueName_Then_Ignored()
  {
    Role role = new RoleBuilder().WithUniqueName("admin").Build();
    role.ClearChanges();

    role.SetUniqueName(TestValues.UniqueName("\tadmin\r\n"));

    Assert.False(role.HasChanges);
    Assert.Equal("admin", role.UniqueName);
  }

  [Fact(DisplayName = "SetUniqueName: it should record a case-only change and reject a disallowed character.")]
  public void Given_CaseOrInternalSpace_When_SetUniqueName_Then_ChangedOrRejected()
  {
    Role role = new RoleBuilder().WithUniqueName("admin").Build();
    role.ClearChanges();

    role.SetUniqueName(TestValues.UniqueName("ADMIN"));
    Assert.Equal("ADMIN", role.UniqueName);
    Assert.Equal("ADMIN", role.UniqueNameNormalized);
    RoleUniqueNameChanged changed = Assert.IsType<RoleUniqueNameChanged>(Assert.Single(role.Changes));
    Assert.Equal("admin", changed.UniqueName.Old);
    Assert.Equal("ADMIN", changed.UniqueName.New);

    FluentValidation.ValidationException exception = Assert.Throws<FluentValidation.ValidationException>(() => TestValues.UniqueName("admin user"));
    Assert.Contains(exception.Errors, error => error.ErrorCode == "AllowedCharactersValidator");
  }

  [Theory(DisplayName = "Update: it should clear the description when the value is null, empty or white space.")]
  [InlineData(null)]
  [InlineData("")]
  [InlineData("   ")]
  public void Given_EmptyDescription_When_Update_Then_Cleared(string? description)
  {
    string displayName = _faker.Commerce.Department().Trim();
    Role role = new RoleBuilder().WithUniqueName("admin").WithDisplayName(displayName).WithDescription(_faker.Lorem.Sentence()).Build();
    role.ClearChanges();

    Apply(role, null, new Optional<string>(description), null);

    Assert.Equal(displayName, role.DisplayName);
    Assert.Null(role.Description);
    Assert.Null(Assert.IsType<RoleUpdated>(Assert.Single(role.Changes)).DisplayName);
  }

  [Fact(DisplayName = "Update: it should keep the last custom attribute when keys are duplicated.")]
  public void Given_DuplicateCustomAttributeKeys_When_Update_Then_LastValueKept()
  {
    Role role = new RoleBuilder().WithUniqueName("admin").Build();
    role.ClearChanges();

    Apply(role, null, null, [new CustomAttributeDto("key", "one"), new CustomAttributeDto("key", "two")]);

    Assert.Equal("two", CustomAttributesHelper.Decode(role.CustomAttributes)["key"]);
    RoleUpdated updated = Assert.IsType<RoleUpdated>(Assert.Single(role.Changes));
    IReadOnlyDictionary<string, string> attributes = updated.CustomAttributes!.New!;
    Assert.Single(attributes);
    Assert.Equal("two", attributes["key"]);
  }

  [Fact(DisplayName = "GetEntityId: it should parse the stored entity identifier even when the realm navigation is missing.")]
  public void Given_MissingRealmNavigation_When_GetEntityId_Then_ParsedFromEntityId()
  {
    Role role = new RoleBuilder().WithUniqueName("admin").Build();
    typeof(Role).GetProperty(nameof(Role.RealmId))!.SetValue(role, 1);

    EntityId entity = role.GetEntityId();

    Assert.Equal(role.EntityId, entity.ToString());
    Assert.Equal(Role.EntityType, entity.Type);
    Assert.Equal(role.Id, entity.Id);
  }

  [Fact(DisplayName = "Equals: it should treat the realm as part of the role identity.")]
  public void Given_SameIdInDifferentRealms_When_Equals_Then_NotEqual()
  {
    Guid id = _faker.Random.Guid();
    Role left = new RoleBuilder().WithUniqueName("admin").WithId(id).WithRealm(new RealmBuilder().WithId(_faker.Random.Guid()).Build()).Build();
    Role right = new RoleBuilder().WithUniqueName("admin").WithId(id).WithRealm(new RealmBuilder().WithId(_faker.Random.Guid()).Build()).Build();

    Assert.NotEqual(left.EntityId, right.EntityId);
    Assert.NotEqual(left.GetEntityId(), right.GetEntityId());
    Assert.NotEqual(left, right);
  }

  private static void Apply(
    Role role,
    Optional<string>? displayName = null,
    Optional<string>? description = null,
    IEnumerable<CustomAttributeDto>? customAttributes = null)
  {
    role.Update(
      displayName is null ? null : new Optional<DisplayName>(DisplayName.TryCreate(displayName.Value)),
      description is null ? null : new Optional<Description>(Description.TryCreate(description.Value)),
      customAttributes?.ToValueObjects());
  }

  private string Key() => _faker.Random.String2(8, "abcdefghijklmnopqrstuvwxyz");
}
