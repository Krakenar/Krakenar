using Bogus;
using Krakenar.Builders;
using Krakenar.Core.Contents.Events;
using Krakenar.Core.Fields;

namespace Krakenar.Core.Contents;

[Trait(Traits.Category, Categories.Unit)]
public class ContentTypeFieldDefinitionTests
{
  private readonly Faker _faker = new();

  [Fact(DisplayName = "SetField: it should add a field definition and raise ContentTypeFieldChanged.")]
  public void Given_NewField_When_SetField_Then_Added()
  {
    ContentType contentType = new ContentTypeBuilder().WithUniqueName("Article").Build();
    contentType.ClearChanges();

    FieldDefinition field = new FieldDefinitionBuilder()
      .WithUniqueName("Title")
      .WithDisplayName("Title")
      .WithIsRequired()
      .Build();
    DateTime changedOn = new(2026, 12, 18, 12, 0, 0, DateTimeKind.Utc);

    contentType.SetField(field, changedOn);

    Assert.Equal(field, Assert.Single(contentType.Fields));
    Assert.True(contentType.HasField(field.Id));
    Assert.True(contentType.HasField(field.UniqueName));
    Assert.Equal(field, contentType.FindField(field.Id));
    Assert.Equal(field, contentType.FindField(field.UniqueName));
    Assert.Equal(changedOn, contentType.UpdatedOn);

    ContentTypeFieldChanged @event = Assert.IsType<ContentTypeFieldChanged>(Assert.Single(contentType.Changes));
    Assert.Equal(field, @event.Field);
  }

  [Fact(DisplayName = "SetField: it should replace an existing field definition when the id matches.")]
  public void Given_ExistingField_When_SetField_Then_Replaced()
  {
    ContentType contentType = new ContentTypeBuilder().WithUniqueName("Article").Build();
    FieldDefinition original = new FieldDefinitionBuilder().WithUniqueName("Title").WithDisplayName("Title").Build();
    contentType.SetField(original);
    contentType.ClearChanges();

    FieldDefinition updated = original with
    {
      DisplayName = new DisplayName("Headline"),
      IsRequired = true,
      Placeholder = new Placeholder("Enter a title")
    };

    contentType.SetField(updated);

    Assert.Equal(updated, Assert.Single(contentType.Fields));
    Assert.Equal("Headline", contentType.FindField(original.Id).DisplayName?.Value);
    Assert.True(contentType.FindField(original.Id).IsRequired);
    Assert.Equal("Enter a title", contentType.FindField(original.Id).Placeholder?.Value);
    Assert.IsType<ContentTypeFieldChanged>(Assert.Single(contentType.Changes));
  }

  [Fact(DisplayName = "SetField: it should rename a field unique name when the id matches.")]
  public void Given_ExistingField_When_SetFieldWithNewUniqueName_Then_Renamed()
  {
    ContentType contentType = new ContentTypeBuilder().WithUniqueName("Article").Build();
    FieldDefinition original = new FieldDefinitionBuilder().WithUniqueName("Title").Build();
    contentType.SetField(original);
    contentType.ClearChanges();

    FieldDefinition renamed = original with { UniqueName = new Identifier("Headline") };
    contentType.SetField(renamed);

    Assert.False(contentType.HasField(new Identifier("Title")));
    Assert.True(contentType.HasField(new Identifier("Headline")));
    Assert.Equal(renamed, contentType.FindField(original.Id));
    Assert.IsType<ContentTypeFieldChanged>(Assert.Single(contentType.Changes));
  }

  [Fact(DisplayName = "SetField: it should be a no-op when the field definition is unchanged.")]
  public void Given_EqualField_When_SetField_Then_NoChanges()
  {
    ContentType contentType = new ContentTypeBuilder().WithUniqueName("Article").Build();
    FieldDefinition field = new FieldDefinitionBuilder().WithUniqueName("Title").Build();
    contentType.SetField(field);
    contentType.ClearChanges();

    contentType.SetField(field);

    Assert.Empty(contentType.Changes);
    Assert.Equal(2, contentType.Version);
  }

  [Fact(DisplayName = "SetField: it should throw IncompatibleFieldDefinitionException when adding a variant field to an invariant content type.")]
  public void Given_InvariantContentType_When_SetVariantField_Then_IncompatibleFieldDefinitionException()
  {
    ContentType contentType = new ContentTypeBuilder().WithUniqueName("Settings").WithIsInvariant().Build();
    FieldDefinition field = new FieldDefinitionBuilder().WithUniqueName("Locale").WithIsInvariant(false).Build();

    IncompatibleFieldDefinitionException exception = Assert.Throws<IncompatibleFieldDefinitionException>(
      () => contentType.SetField(field));

    Assert.Equal(contentType.RealmId?.ToGuid(), exception.Data["RealmId"]);
    Assert.Equal(contentType.EntityId, exception.Data["ContentTypeId"]);
    Assert.Equal(field.Id, exception.Data["FieldId"]);
    Assert.Equal(nameof(FieldDefinition.IsInvariant), exception.Data["PropertyName"]);
    Assert.Empty(contentType.Fields);
  }

  [Fact(DisplayName = "SetField: it should allow an invariant field on an invariant content type.")]
  public void Given_InvariantContentType_When_SetInvariantField_Then_Added()
  {
    ContentType contentType = new ContentTypeBuilder().WithUniqueName("Settings").WithIsInvariant().Build();
    contentType.ClearChanges();

    FieldDefinition field = new FieldDefinitionBuilder().WithUniqueName("SiteName").WithIsInvariant().Build();
    contentType.SetField(field);

    Assert.Equal(field, Assert.Single(contentType.Fields));
    Assert.IsType<ContentTypeFieldChanged>(Assert.Single(contentType.Changes));
  }

  [Fact(DisplayName = "SetField: it should throw FieldUniqueNameAlreadyUsedException when unique name is used by another field.")]
  public void Given_DuplicateUniqueName_When_SetField_Then_FieldUniqueNameAlreadyUsedException()
  {
    ContentType contentType = new ContentTypeBuilder().WithUniqueName("Article").Build();
    FieldDefinition existing = new FieldDefinitionBuilder().WithUniqueName("Title").Build();
    contentType.SetField(existing);

    FieldDefinition conflict = new FieldDefinitionBuilder().WithUniqueName("Title").Build();

    FieldUniqueNameAlreadyUsedException exception = Assert.Throws<FieldUniqueNameAlreadyUsedException>(
      () => contentType.SetField(conflict));

    Assert.Equal(contentType.RealmId?.ToGuid(), exception.Data["RealmId"]);
    Assert.Equal(contentType.EntityId, exception.Data["ContentTypeId"]);
    Assert.Equal(conflict.Id, exception.Data["FieldDefinitionId"]);
    Assert.Equal(existing.Id, exception.Data["ConflictId"]);
    Assert.Equal("Title", exception.Data["AttemptedValue"]);
    Assert.Equal(nameof(FieldDefinition.UniqueName), exception.Data["PropertyName"]);
    Assert.Single(contentType.Fields);
  }

  [Fact(DisplayName = "SetField: it should throw FieldTypeCannotBeChangedException when FieldTypeId differs for an existing field.")]
  public void Given_ExistingField_When_SetFieldWithDifferentFieldType_Then_FieldTypeCannotBeChangedException()
  {
    ContentType contentType = new ContentTypeBuilder().WithUniqueName("Article").Build();
    FieldTypeId originalFieldTypeId = FieldTypeId.NewId(realmId: null);
    FieldDefinition original = new FieldDefinitionBuilder()
      .WithUniqueName("Title")
      .WithFieldTypeId(originalFieldTypeId)
      .Build();
    contentType.SetField(original);
    contentType.ClearChanges();

    FieldTypeId attemptedFieldTypeId = FieldTypeId.NewId(realmId: null);
    FieldDefinition updated = original with { FieldTypeId = attemptedFieldTypeId };

    FieldTypeCannotBeChangedException exception = Assert.Throws<FieldTypeCannotBeChangedException>(
      () => contentType.SetField(updated));

    Assert.Equal(contentType.RealmId?.ToGuid(), exception.Data["RealmId"]);
    Assert.Equal(contentType.EntityId, exception.Data["ContentTypeId"]);
    Assert.Equal(original.Id, exception.Data["FieldDefinitionId"]);
    Assert.Equal(originalFieldTypeId.EntityId, exception.Data["ExpectedFieldTypeId"]);
    Assert.Equal(attemptedFieldTypeId.EntityId, exception.Data["AttemptedFieldTypeId"]);
    Assert.Equal(nameof(FieldDefinition.FieldTypeId), exception.Data["PropertyName"]);
    Assert.Equal(original, Assert.Single(contentType.Fields));
    Assert.Empty(contentType.Changes);
  }

  [Fact(DisplayName = "RemoveField: it should remove a field definition and raise ContentTypeFieldRemoved.")]
  public void Given_ExistingField_When_RemoveField_Then_Removed()
  {
    ContentType contentType = new ContentTypeBuilder().WithUniqueName("Article").Build();
    FieldDefinition first = new FieldDefinitionBuilder().WithUniqueName("Title").Build();
    FieldDefinition second = new FieldDefinitionBuilder().WithUniqueName("Body").Build();
    contentType.SetField(first);
    contentType.SetField(second);
    contentType.ClearChanges();

    DateTime removedOn = new(2026, 12, 18, 15, 30, 0, DateTimeKind.Utc);
    contentType.RemoveField(first.Id, removedOn);

    Assert.Equal(second, Assert.Single(contentType.Fields));
    Assert.False(contentType.HasField(first.Id));
    Assert.True(contentType.HasField(second.Id));
    Assert.Equal(second, contentType.FindField(second.UniqueName));
    Assert.Equal(removedOn, contentType.UpdatedOn);

    ContentTypeFieldRemoved @event = Assert.IsType<ContentTypeFieldRemoved>(Assert.Single(contentType.Changes));
    Assert.Equal(first.Id, @event.FieldId);
  }

  [Fact(DisplayName = "RemoveField: it should throw FieldDefinitionNotFoundException when the field does not exist.")]
  public void Given_MissingField_When_RemoveField_Then_FieldDefinitionNotFoundException()
  {
    ContentType contentType = new ContentTypeBuilder().WithUniqueName("Article").Build();
    contentType.ClearChanges();
    Guid missingId = _faker.Random.Guid();

    FieldDefinitionNotFoundException exception = Assert.Throws<FieldDefinitionNotFoundException>(
      () => contentType.RemoveField(missingId));

    Assert.Equal(contentType.RealmId?.ToGuid(), exception.Data["RealmId"]);
    Assert.Equal(contentType.EntityId, exception.Data["ContentTypeId"]);
    Assert.Equal(missingId.ToString(), exception.Data["AttemptedValue"]);
    Assert.Equal("FieldId", exception.Data["PropertyName"]);
    Assert.Empty(contentType.Changes);
  }

  [Fact(DisplayName = "SwapFields: it should swap two field definitions by id and raise ContentTypeFieldsSwapped.")]
  public void Given_TwoFields_When_SwapFieldsById_Then_OrderSwapped()
  {
    ContentType contentType = new ContentTypeBuilder().WithUniqueName("Article").Build();
    FieldDefinition first = new FieldDefinitionBuilder().WithUniqueName("Title").Build();
    FieldDefinition second = new FieldDefinitionBuilder().WithUniqueName("Body").Build();
    contentType.SetField(first);
    contentType.SetField(second);
    contentType.ClearChanges();

    contentType.SwapFields(first.Id.ToString(), second.Id.ToString());

    Assert.Equal([second, first], contentType.Fields);
    Assert.Equal(second, contentType.FindField(second.Id));
    Assert.Equal(first, contentType.FindField(first.UniqueName));

    ContentTypeFieldsSwapped @event = Assert.IsType<ContentTypeFieldsSwapped>(Assert.Single(contentType.Changes));
    Assert.Equal(first.Id, @event.FirstId);
    Assert.Equal(second.Id, @event.SecondId);
  }

  [Fact(DisplayName = "SwapFields: it should swap two field definitions by unique name.")]
  public void Given_TwoFields_When_SwapFieldsByUniqueName_Then_OrderSwapped()
  {
    ContentType contentType = new ContentTypeBuilder().WithUniqueName("Article").Build();
    FieldDefinition first = new FieldDefinitionBuilder().WithUniqueName("Title").Build();
    FieldDefinition second = new FieldDefinitionBuilder().WithUniqueName("Body").Build();
    contentType.SetField(first);
    contentType.SetField(second);
    contentType.ClearChanges();

    contentType.SwapFields("Title", "Body");

    Assert.Equal([second, first], contentType.Fields);
    ContentTypeFieldsSwapped @event = Assert.IsType<ContentTypeFieldsSwapped>(Assert.Single(contentType.Changes));
    Assert.Equal(first.Id, @event.FirstId);
    Assert.Equal(second.Id, @event.SecondId);
  }

  [Fact(DisplayName = "SwapFields: it should swap when resolving mixed id and unique name.")]
  public void Given_TwoFields_When_SwapFieldsMixedResolvers_Then_OrderSwapped()
  {
    ContentType contentType = new ContentTypeBuilder().WithUniqueName("Article").Build();
    FieldDefinition first = new FieldDefinitionBuilder().WithUniqueName("Title").Build();
    FieldDefinition second = new FieldDefinitionBuilder().WithUniqueName("Body").Build();
    contentType.SetField(first);
    contentType.SetField(second);
    contentType.ClearChanges();

    contentType.SwapFields(first.Id.ToString(), "Body");

    Assert.Equal([second, first], contentType.Fields);
    Assert.IsType<ContentTypeFieldsSwapped>(Assert.Single(contentType.Changes));
  }

  [Fact(DisplayName = "SwapFields: it should be a no-op when both values resolve to the same field.")]
  public void Given_SameField_When_SwapFields_Then_NoChanges()
  {
    ContentType contentType = new ContentTypeBuilder().WithUniqueName("Article").Build();
    FieldDefinition field = new FieldDefinitionBuilder().WithUniqueName("Title").Build();
    contentType.SetField(field);
    contentType.ClearChanges();

    contentType.SwapFields(field.Id.ToString(), "Title");

    Assert.Empty(contentType.Changes);
    Assert.Equal(field, Assert.Single(contentType.Fields));
  }

  [Fact(DisplayName = "SwapFields: it should throw FieldDefinitionNotFoundException when the first field is missing.")]
  public void Given_MissingFirstField_When_SwapFields_Then_FieldDefinitionNotFoundException()
  {
    ContentType contentType = new ContentTypeBuilder().WithUniqueName("Article").Build();
    FieldDefinition field = new FieldDefinitionBuilder().WithUniqueName("Title").Build();
    contentType.SetField(field);
    string missing = _faker.Random.Guid().ToString();

    FieldDefinitionNotFoundException exception = Assert.Throws<FieldDefinitionNotFoundException>(
      () => contentType.SwapFields(missing, field.Id.ToString()));

    Assert.Equal(contentType.EntityId, exception.Data["ContentTypeId"]);
    Assert.Equal(missing, exception.Data["AttemptedValue"]);
    Assert.Equal("First", exception.Data["PropertyName"]);
  }

  [Fact(DisplayName = "SwapFields: it should throw FieldDefinitionNotFoundException when the second field is missing.")]
  public void Given_MissingSecondField_When_SwapFields_Then_FieldDefinitionNotFoundException()
  {
    ContentType contentType = new ContentTypeBuilder().WithUniqueName("Article").Build();
    FieldDefinition field = new FieldDefinitionBuilder().WithUniqueName("Title").Build();
    contentType.SetField(field);

    FieldDefinitionNotFoundException exception = Assert.Throws<FieldDefinitionNotFoundException>(
      () => contentType.SwapFields("Title", "Missing"));

    Assert.Equal(contentType.EntityId, exception.Data["ContentTypeId"]);
    Assert.Equal("Missing", exception.Data["AttemptedValue"]);
    Assert.Equal("Second", exception.Data["PropertyName"]);
  }

  [Fact(DisplayName = "FindField: it should throw InvalidOperationException when the field is missing.")]
  public void Given_MissingField_When_FindField_Then_InvalidOperationException()
  {
    ContentType contentType = new ContentTypeBuilder().WithUniqueName("Article").Build();

    Assert.Throws<InvalidOperationException>(() => contentType.FindField(_faker.Random.Guid()));
    Assert.Throws<InvalidOperationException>(() => contentType.FindField(new Identifier("Missing")));
  }

  [Fact(DisplayName = "ResolveField: it should resolve by id or unique name.")]
  public void Given_ExistingField_When_ResolveField_Then_Found()
  {
    ContentType contentType = new ContentTypeBuilder().WithUniqueName("Article").Build();
    FieldDefinition field = new FieldDefinitionBuilder().WithUniqueName("Title").Build();
    contentType.SetField(field);

    Assert.Equal(field, contentType.ResolveField(field.Id.ToString()));
    Assert.Equal(field, contentType.ResolveField("Title"));
  }

  [Fact(DisplayName = "ResolveField: it should return null when the field cannot be resolved.")]
  public void Given_MissingOrInvalid_When_ResolveField_Then_Null()
  {
    ContentType contentType = new ContentTypeBuilder().WithUniqueName("Article").Build();

    Assert.Null(contentType.ResolveField(_faker.Random.Guid().ToString()));
    Assert.Null(contentType.ResolveField("Missing"));
    Assert.Null(contentType.ResolveField("1-invalid"));
  }

  [Fact(DisplayName = "TryGetField: field unique names are case-sensitive.")]
  public void Given_DifferentCasing_When_TryGetField_Then_NotFound()
  {
    ContentType contentType = new ContentTypeBuilder().WithUniqueName("Article").Build();
    FieldDefinition field = new FieldDefinitionBuilder().WithUniqueName("Title").Build();
    contentType.SetField(field);

    Assert.NotNull(contentType.TryGetField(new Identifier("Title")));
    Assert.Null(contentType.TryGetField(new Identifier("title")));
    Assert.Null(contentType.ResolveField("title"));
  }
}
