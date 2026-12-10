using Bogus;
using Krakenar.Builders;
using Krakenar.Contracts;
using Krakenar.Core.Realms;
using Krakenar.Core.Roles.Events;

namespace Krakenar.Core.Roles;

[Trait(Traits.Category, Categories.Unit)]
public class RoleTests
{
  private readonly Faker _faker = new();

  [Fact(DisplayName = "Constructor: it should create a role and raise RoleCreated.")]
  public void Given_ValidArguments_When_Constructed_Then_RoleCreated()
  {
    Realm realm = new RealmBuilder().Build();
    Guid id = _faker.Random.Guid();
    DateTime createdOn = new(2026, 12, 9, 12, 0, 0, DateTimeKind.Utc);
    Role role = new RoleBuilder()
      .WithUniqueName("  editor  ")
      .WithRealm(realm)
      .WithId(id)
      .WithCreatedOn(createdOn)
      .Build();

    Assert.Equal("editor", role.UniqueName.Value);
    Assert.Equal(id, role.EntityId);
    Assert.Equal(new RealmId(realm.Id), role.RealmId);
    Assert.Equal(1, role.Version);
    Assert.False(role.IsDeleted);
    Assert.Equal(createdOn, role.CreatedOn);
    Assert.Equal(createdOn, role.UpdatedOn);

    EntityKey entityKey = role.GetEntityKey();
    Assert.Equal(Role.EntityType, entityKey.Type);
    Assert.Equal(id, entityKey.Id);
    Assert.Equal(new RealmId(realm.Id), entityKey.RealmId);

    RoleCreated @event = Assert.IsType<RoleCreated>(Assert.Single(role.Changes));
    Assert.Equal("editor", @event.UniqueName.Value);
  }

  [Fact(DisplayName = "Constructor: it should allow creating a role without a realm.")]
  public void Given_NoRealm_When_Constructed_Then_RealmIdIsNull()
  {
    Role role = new RoleBuilder().WithUniqueName("admin").Build();

    Assert.NotEqual(Guid.Empty, role.EntityId);
    Assert.Null(role.RealmId);
    Assert.Null(role.GetEntityKey().RealmId);
  }

  [Fact(DisplayName = "Delete: it should delete the role and raise RoleDeleted.")]
  public void Given_NotDeleted_When_Delete_Then_Deleted()
  {
    Role role = new RoleBuilder().WithUniqueName("editor").Build();
    role.ClearChanges();
    DateTime deletedOn = new(2026, 12, 9, 13, 0, 0, DateTimeKind.Utc);

    role.Delete(deletedOn);

    Assert.True(role.IsDeleted);
    Assert.Equal(2, role.Version);
    Assert.Equal(deletedOn, role.UpdatedOn);
    Assert.IsType<RoleDeleted>(Assert.Single(role.Changes));
  }

  [Fact(DisplayName = "Delete: it should be a no-op when the role is already deleted.")]
  public void Given_AlreadyDeleted_When_Delete_Then_NoChanges()
  {
    Role role = new RoleBuilder().WithUniqueName("editor").Build();
    role.Delete();
    role.ClearChanges();

    role.Delete();

    Assert.True(role.IsDeleted);
    Assert.Equal(2, role.Version);
    Assert.Empty(role.Changes);
  }

  [Fact(DisplayName = "SetUniqueName: it should update the unique name and raise RoleUniqueNameChanged.")]
  public void Given_DifferentUniqueName_When_SetUniqueName_Then_Updated()
  {
    Role role = new RoleBuilder().WithUniqueName("editor").Build();
    role.ClearChanges();

    role.SetUniqueName(TestValues.UniqueName("moderator"));

    Assert.Equal("moderator", role.UniqueName.Value);
    Assert.Equal(2, role.Version);
    RoleUniqueNameChanged @event = Assert.IsType<RoleUniqueNameChanged>(Assert.Single(role.Changes));
    Assert.Equal("moderator", @event.UniqueName.Value);
  }

  [Fact(DisplayName = "SetUniqueName: it should ignore an equal unique name.")]
  public void Given_EqualUniqueName_When_SetUniqueName_Then_NoChanges()
  {
    Role role = new RoleBuilder().WithUniqueName("editor").Build();
    role.ClearChanges();

    role.SetUniqueName(TestValues.UniqueName("  editor  "));

    Assert.Equal(1, role.Version);
    Assert.Empty(role.Changes);
  }

  [Fact(DisplayName = "Update: it should update display name, description and custom attributes.")]
  public void Given_Changes_When_Update_Then_Updated()
  {
    Role role = new RoleBuilder().WithUniqueName("editor").Build();
    role.ClearChanges();

    Dictionary<Identifier, CustomAttributeValue> customAttributes = new()
    {
      [new Identifier("scope")] = new CustomAttributeValue("articles")
    };

    role.Update(
      new Optional<DisplayName>(new DisplayName("Editor")),
      new Optional<Description>(new Description("Can edit content.")),
      customAttributes);

    Assert.Equal("Editor", role.DisplayName?.Value);
    Assert.Equal("Can edit content.", role.Description?.Value);
    Assert.Single(role.CustomAttributes);
    Assert.Equal("articles", role.CustomAttributes[new Identifier("scope")].Value);
    Assert.Equal(2, role.Version);
    Assert.IsType<RoleUpdated>(Assert.Single(role.Changes));
  }

  [Fact(DisplayName = "Update: it should be a no-op when no values change.")]
  public void Given_NoChanges_When_Update_Then_NoEventRaised()
  {
    Role role = new RoleBuilder()
      .WithUniqueName("editor")
      .WithDisplayName("Editor")
      .WithDescription("Desc")
      .WithCustomAttribute("scope", "articles")
      .Build();
    role.ClearChanges();

    role.Update(null, null, null);
    role.Update(
      new Optional<DisplayName>(new DisplayName("Editor")),
      new Optional<Description>(new Description("Desc")),
      new Dictionary<Identifier, CustomAttributeValue> { [new Identifier("scope")] = new CustomAttributeValue("articles") });

    Assert.Empty(role.Changes);
  }

  [Fact(DisplayName = "ToString: it should use DisplayName when set, otherwise UniqueName.")]
  public void Given_Role_When_ToString_Then_FormattedString()
  {
    Role withoutDisplayName = new RoleBuilder().WithUniqueName("editor").Build();
    Assert.StartsWith("editor | ", withoutDisplayName.ToString());

    Role withDisplayName = new RoleBuilder().WithUniqueName("editor").WithDisplayName("Content Editor").Build();
    Assert.StartsWith("Content Editor | ", withDisplayName.ToString());
  }
}
