using Krakenar.Builders;
using Krakenar.Core.Contents;
using Krakenar.Core.Localization;

namespace Krakenar.Core.Fields.Validators;

[Trait(Traits.Category, Categories.Unit)]
public class FieldValueFailureTests
{
  [Fact(DisplayName = "RequiredFieldFailure: it should expose FieldValues and the field definition state.")]
  public void Given_FieldDefinition_When_RequiredFieldFailure_Then_StateSet()
  {
    FieldDefinition field = new FieldDefinitionBuilder().WithUniqueName("Title").WithIsRequired().Build();

    RequiredFieldFailure failure = new(field);

    Assert.Equal("RequiredFieldValidator", failure.ErrorCode);
    Assert.Equal("FieldValues", failure.PropertyName);
    Assert.Null(failure.AttemptedValue);
    FieldDefinitionState state = Assert.IsType<FieldDefinitionState>(failure.CustomState);
    Assert.Equal(field.Id, state.Id);
    Assert.Equal(field.UniqueName.Value, state.Name);
  }

  [Fact(DisplayName = "UndefinedFieldFailure: it should expose the attempted value and field id.")]
  public void Given_UnknownFieldId_When_UndefinedFieldFailure_Then_StateSet()
  {
    ContentType contentType = new ContentTypeBuilder().WithUniqueName("Article").WithDisplayName("Article").Build();
    Guid fieldId = Guid.NewGuid();
    FieldValue fieldValue = new("value");

    UndefinedFieldFailure failure = new(contentType, fieldId, fieldValue);

    Assert.Equal("FieldDefinitionValidator", failure.ErrorCode);
    Assert.Equal("FieldValues", failure.PropertyName);
    Assert.Equal(fieldValue.Value, failure.AttemptedValue);
    Assert.Contains("Article", failure.ErrorMessage);
    FieldDefinitionState state = Assert.IsType<FieldDefinitionState>(failure.CustomState);
    Assert.Equal(fieldId, state.Id);
    Assert.Null(state.Name);
  }

  [Fact(DisplayName = "IncompatibleFieldFailure: it should describe an invariant field saved on a locale.")]
  public void Given_InvariantFieldOnLocale_When_IncompatibleFieldFailure_Then_MessageSet()
  {
    FieldDefinition field = new FieldDefinitionBuilder().WithUniqueName("Slug").WithIsInvariant().Build();
    FieldValue fieldValue = new("home");

    IncompatibleFieldFailure failure = new(field, fieldValue);

    Assert.Equal("InvariantFieldValidator", failure.ErrorCode);
    Assert.Equal("FieldValues", failure.PropertyName);
    Assert.Equal(fieldValue.Value, failure.AttemptedValue);
    Assert.Contains("invariant", failure.ErrorMessage);
    FieldDefinitionState state = Assert.IsType<FieldDefinitionState>(failure.CustomState);
    Assert.Equal(field.Id, state.Id);
    Assert.Equal(field.UniqueName.Value, state.Name);
  }

  [Fact(DisplayName = "FieldConflictFailure: it should expose the conflicting content id.")]
  public void Given_Conflict_When_FieldConflictFailure_Then_StateSet()
  {
    FieldDefinition field = new FieldDefinitionBuilder().WithUniqueName("Slug").WithIsUnique().Build();
    FieldValue fieldValue = new("home");
    ContentId conflictId = ContentId.NewId(null);

    FieldConflictFailure failure = new(field, fieldValue, conflictId);

    Assert.Equal("UniqueFieldValidator", failure.ErrorCode);
    Assert.Equal("FieldValues", failure.PropertyName);
    Assert.Equal(fieldValue.Value, failure.AttemptedValue);
    FieldConflictState state = Assert.IsType<FieldConflictState>(failure.CustomState);
    Assert.Equal(field.Id, state.Id);
    Assert.Equal(field.UniqueName.Value, state.Name);
    Assert.Equal(conflictId.EntityId, state.ContentId);
  }

  [Fact(DisplayName = "FieldValueConflictException: it should store content, language and errors.")]
  public void Given_Conflicts_When_FieldValueConflictException_Then_DataSet()
  {
    ContentId contentId = ContentId.NewId(null);
    LanguageId languageId = LanguageId.NewId(null);
    FieldDefinition field = new FieldDefinitionBuilder().WithUniqueName("Slug").Build();
    FieldConflictFailure failure = new(field, new FieldValue("home"), ContentId.NewId(null));

    FieldValueConflictException exception = new(contentId, languageId, [failure]);

    Assert.Equal(contentId.EntityId, exception.Data["ContentId"]);
    Assert.Equal(languageId.EntityId, exception.Data["LanguageId"]);
    Assert.Same(failure, Assert.Single((IEnumerable<FieldConflictFailure>)exception.Data["Errors"]!));
  }
}
