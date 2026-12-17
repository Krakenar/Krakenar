using Krakenar.Contracts;
using Krakenar.Contracts.Fields;
using Krakenar.Core.Fields.Events;
using Krakenar.Core.Fields.Settings;
using Krakenar.Core.Settings;

namespace Krakenar.Core.Fields;

[Trait(Traits.Category, Categories.Unit)]
public class FieldTypeTests
{
  private readonly UniqueNameSettings _uniqueNameSettings = new();

  [Fact(DisplayName = "ctor: it should create a field type and raise FieldTypeCreated and settings changed.")]
  public void Given_ValidArguments_When_Constructed_Then_FieldTypeCreated()
  {
    FieldTypeId id = FieldTypeId.NewId(realmId: null);
    UniqueName uniqueName = new(_uniqueNameSettings, "Skills");
    SelectSettings settings = new([new SelectOption("Architecture", value: "architecture")], isMultiple: true);
    DateTime createdOn = new(2026, 12, 17, 12, 0, 0, DateTimeKind.Utc);

    FieldType fieldType = new(id, uniqueName, settings, createdOn);

    Assert.Equal(id, fieldType.Id);
    Assert.Equal(uniqueName, fieldType.UniqueName);
    Assert.Equal(DataType.Select, fieldType.DataType);
    Assert.Equal(settings, fieldType.Settings);
    Assert.Null(fieldType.DisplayName);
    Assert.Null(fieldType.Description);
    Assert.False(fieldType.IsDeleted);
    Assert.Equal(2, fieldType.Version);
    Assert.Equal(createdOn, fieldType.CreatedOn);
    Assert.Equal(createdOn, fieldType.UpdatedOn);

    Assert.Collection(
      fieldType.Changes,
      e =>
      {
        FieldTypeCreated created = Assert.IsType<FieldTypeCreated>(e);
        Assert.Equal(uniqueName, created.UniqueName);
        Assert.Equal(DataType.Select, created.DataType);
      },
      e =>
      {
        FieldTypeSelectSettingsChanged changed = Assert.IsType<FieldTypeSelectSettingsChanged>(e);
        Assert.Equal(settings, changed.Settings);
      });

    EntityKey key = fieldType.GetEntityKey();
    Assert.Equal(FieldType.EntityType, key.Type);
    Assert.Equal(id.EntityId, key.Id);
    Assert.Equal(id.RealmId, key.RealmId);
  }

  [Fact(DisplayName = "Delete: it should delete the field type once and ignore subsequent calls.")]
  public void Given_FieldType_When_Delete_Then_DeletedOnce()
  {
    FieldType fieldType = Create(new BooleanSettings());
    fieldType.ClearChanges();
    long versionBefore = fieldType.Version;
    DateTime deletedOn = new(2026, 12, 17, 13, 0, 0, DateTimeKind.Utc);

    fieldType.Delete(deletedOn);
    Assert.True(fieldType.IsDeleted);
    Assert.Equal(versionBefore + 1, fieldType.Version);
    Assert.Equal(deletedOn, fieldType.UpdatedOn);
    Assert.IsType<FieldTypeDeleted>(Assert.Single(fieldType.Changes));

    fieldType.ClearChanges();
    fieldType.Delete();
    Assert.True(fieldType.IsDeleted);
    Assert.Equal(versionBefore + 1, fieldType.Version);
    Assert.Empty(fieldType.Changes);
  }

  [Fact(DisplayName = "SetSettings: it should update settings when changed and ignore equivalent settings.")]
  public void Given_StringSettings_When_SetSettings_Then_UpdatedOnlyWhenDifferent()
  {
    StringSettings initial = new(minimumLength: 1, maximumLength: 32);
    FieldType fieldType = Create(initial);
    fieldType.ClearChanges();
    long versionBefore = fieldType.Version;

    fieldType.SetSettings(new StringSettings(minimumLength: 1, maximumLength: 32));
    Assert.Equal(versionBefore, fieldType.Version);
    Assert.Empty(fieldType.Changes);

    StringSettings next = new(minimumLength: 2, maximumLength: 64, pattern: "^[a-z]+$");
    DateTime changedOn = new(2026, 12, 17, 14, 0, 0, DateTimeKind.Utc);
    fieldType.SetSettings(next, changedOn);

    Assert.Equal(next, fieldType.Settings);
    Assert.Equal(versionBefore + 1, fieldType.Version);
    Assert.Equal(changedOn, fieldType.UpdatedOn);
    FieldTypeStringSettingsChanged @event = Assert.IsType<FieldTypeStringSettingsChanged>(Assert.Single(fieldType.Changes));
    Assert.Equal(next, @event.Settings);
  }

  [Fact(DisplayName = "SetSettings: it should throw FieldDataTypeMismatchException when the settings data type does not match.")]
  public void Given_MismatchedDataType_When_SetSettings_Then_FieldDataTypeMismatchException()
  {
    FieldType fieldType = Create(new BooleanSettings());

    FieldDataTypeMismatchException exception = Assert.Throws<FieldDataTypeMismatchException>(
      () => fieldType.SetSettings(new TagsSettings()));

    Assert.Equal("settings", exception.ParamName);
    Assert.Equal(fieldType.EntityId, exception.Data["FieldTypeId"]);
    Assert.Equal(DataType.Boolean, exception.Data["ExpectedType"]);
    Assert.Equal(DataType.Tags, exception.Data["ActualType"]);
  }

  [Fact(DisplayName = "SetUniqueName: it should update UniqueName when changed and ignore when equal.")]
  public void Given_UniqueName_When_SetUniqueName_Then_UpdatedOnlyWhenDifferent()
  {
    FieldType fieldType = Create(new TagsSettings());
    fieldType.ClearChanges();
    long versionBefore = fieldType.Version;

    fieldType.SetUniqueName(fieldType.UniqueName);
    Assert.Equal(versionBefore, fieldType.Version);
    Assert.Empty(fieldType.Changes);

    UniqueName uniqueName = new(_uniqueNameSettings, "Keywords");
    DateTime changedOn = new(2026, 12, 17, 15, 0, 0, DateTimeKind.Utc);
    fieldType.SetUniqueName(uniqueName, changedOn);

    Assert.Equal(uniqueName, fieldType.UniqueName);
    Assert.Equal(versionBefore + 1, fieldType.Version);
    Assert.Equal(changedOn, fieldType.UpdatedOn);
    FieldTypeUniqueNameChanged @event = Assert.IsType<FieldTypeUniqueNameChanged>(Assert.Single(fieldType.Changes));
    Assert.Equal(uniqueName, @event.UniqueName);
  }

  [Fact(DisplayName = "Update: it should update DisplayName and Description, clear optional fields, and ignore no-op updates.")]
  public void Given_Updates_When_Update_Then_StateAndEventsReflectChanges()
  {
    FieldType fieldType = Create(new DateTimeSettings());
    fieldType.ClearChanges();
    long versionBefore = fieldType.Version;

    DisplayName displayName = new("Published On");
    Description description = new("Publication date.");
    DateTime updatedOn = new(2026, 12, 17, 16, 0, 0, DateTimeKind.Utc);

    fieldType.Update(new Optional<DisplayName>(displayName), new Optional<Description>(description), updatedOn);

    Assert.Equal(displayName, fieldType.DisplayName);
    Assert.Equal(description, fieldType.Description);
    Assert.Equal(versionBefore + 1, fieldType.Version);
    Assert.Equal(updatedOn, fieldType.UpdatedOn);
    Assert.IsType<FieldTypeUpdated>(Assert.Single(fieldType.Changes));

    fieldType.ClearChanges();
    fieldType.Update(new Optional<DisplayName>(displayName), new Optional<Description>(description));
    Assert.Equal(versionBefore + 1, fieldType.Version);
    Assert.Empty(fieldType.Changes);

    Description updatedDescription = new("Updated description.");
    fieldType.Update(displayName: null, new Optional<Description>(updatedDescription));
    Assert.Equal(displayName, fieldType.DisplayName);
    Assert.Equal(updatedDescription, fieldType.Description);
    Assert.Equal(versionBefore + 2, fieldType.Version);
    Assert.IsType<FieldTypeUpdated>(Assert.Single(fieldType.Changes));

    fieldType.ClearChanges();
    fieldType.Update(new Optional<DisplayName>(null), new Optional<Description>(null));
    Assert.Null(fieldType.DisplayName);
    Assert.Null(fieldType.Description);
    Assert.Equal(versionBefore + 3, fieldType.Version);
    Assert.IsType<FieldTypeUpdated>(Assert.Single(fieldType.Changes));
  }

  [Fact(DisplayName = "ToString: it should use DisplayName when present, otherwise UniqueName.")]
  public void Given_FieldType_When_ToString_Then_Formatted()
  {
    FieldType fieldType = Create(new NumberSettings());
    Assert.Equal($"Skills | {fieldType.GetType()} (Id={fieldType.Id})", fieldType.ToString());

    fieldType.Update(new Optional<DisplayName>(new DisplayName("Skill List")), description: null);
    Assert.Equal($"Skill List | {fieldType.GetType()} (Id={fieldType.Id})", fieldType.ToString());
  }

  private FieldType Create(FieldTypeSettings settings)
  {
    return new FieldType(FieldTypeId.NewId(realmId: null), new UniqueName(_uniqueNameSettings, "Skills"), settings);
  }
}
