using Bogus;
using Krakenar.Builders;
using Krakenar.Core.Contents;
using Krakenar.Core.Fields.Validators;

namespace Krakenar.Core.Fields;

[Trait(Traits.Category, Categories.Unit)]
public class FieldHelperTests
{
  private readonly Faker _faker = new();

  [Fact(DisplayName = "ToDictionary: it should return an empty dictionary when no field values are provided.")]
  public void Given_EmptyFieldValues_When_ToDictionary_Then_Empty()
  {
    ContentType contentType = new ContentTypeBuilder().WithUniqueName("Article").Build();

    IReadOnlyDictionary<Guid, FieldValue> dictionary = FieldHelper.ToDictionary([], contentType);

    Assert.Empty(dictionary);
  }

  [Fact(DisplayName = "ToDictionary: it should resolve field values by unique name and trim the values.")]
  public void Given_UniqueName_When_ToDictionary_Then_ResolvedAndTrimmed()
  {
    FieldDefinition title = new FieldDefinitionBuilder().WithUniqueName("Title").Build();
    FieldDefinition body = new FieldDefinitionBuilder().WithUniqueName("Body").Build();
    ContentType contentType = new ContentTypeBuilder().WithUniqueName("Article").Build();
    contentType.SetField(title);
    contentType.SetField(body);
    KeyValuePair<string, string>[] fieldValues =
    [
      new(title.UniqueName.Value, " Hello "),
      new(body.UniqueName.Value, " World ")
    ];

    IReadOnlyDictionary<Guid, FieldValue> dictionary = FieldHelper.ToDictionary(fieldValues, contentType);

    Assert.Equal(2, dictionary.Count);
    Assert.Equal("Hello", dictionary[title.Id].Value);
    Assert.Equal("World", dictionary[body.Id].Value);
  }

  [Fact(DisplayName = "ToDictionary: it should resolve field values by field definition id.")]
  public void Given_FieldId_When_ToDictionary_Then_Resolved()
  {
    FieldDefinition field = new FieldDefinitionBuilder().WithUniqueName("Title").Build();
    ContentType contentType = new ContentTypeBuilder().WithUniqueName("Article").Build();
    contentType.SetField(field);

    IReadOnlyDictionary<Guid, FieldValue> dictionary = FieldHelper.ToDictionary(
      [new(field.Id.ToString(), "Home")],
      contentType);

    KeyValuePair<Guid, FieldValue> fieldValue = Assert.Single(dictionary);
    Assert.Equal(field.Id, fieldValue.Key);
    Assert.Equal("Home", fieldValue.Value.Value);
  }

  [Fact(DisplayName = "ToDictionary: it should keep the last value when the same field is provided twice.")]
  public void Given_DuplicateField_When_ToDictionary_Then_LastValueKept()
  {
    FieldDefinition field = new FieldDefinitionBuilder().WithUniqueName("Title").Build();
    ContentType contentType = new ContentTypeBuilder().WithUniqueName("Article").Build();
    contentType.SetField(field);
    string first = _faker.Lorem.Word();
    string last = first + "x";

    IReadOnlyDictionary<Guid, FieldValue> dictionary = FieldHelper.ToDictionary(
      [new(field.UniqueName.Value, first), new(field.Id.ToString(), last)],
      contentType);

    KeyValuePair<Guid, FieldValue> fieldValue = Assert.Single(dictionary);
    Assert.Equal(field.Id, fieldValue.Key);
    Assert.Equal(last, fieldValue.Value.Value);
  }

  [Fact(DisplayName = "ToDictionary: it should throw ValidationException when a field is undefined.")]
  public void Given_UndefinedField_When_ToDictionary_Then_ValidationException()
  {
    ContentType contentType = new ContentTypeBuilder().WithUniqueName("Article").Build();

    FluentValidation.ValidationException exception = Assert.Throws<FluentValidation.ValidationException>(
      () => FieldHelper.ToDictionary([new("Missing", "value")], contentType));

    UndefinedFieldFailure failure = Assert.IsType<UndefinedFieldFailure>(Assert.Single(exception.Errors));
    Assert.Equal("FieldDefinitionValidator", failure.ErrorCode);
    Assert.Equal("FieldValues", failure.PropertyName);
    Assert.Equal("value", failure.AttemptedValue);
  }

  [Fact(DisplayName = "ToDictionary: it should collect every undefined field.")]
  public void Given_UndefinedFields_When_ToDictionary_Then_AllFailuresCollected()
  {
    ContentType contentType = new ContentTypeBuilder().WithUniqueName("Article").Build();
    Guid missingId = _faker.Random.Guid();

    FluentValidation.ValidationException exception = Assert.Throws<FluentValidation.ValidationException>(
      () => FieldHelper.ToDictionary(
        [new("Missing", "one"), new(missingId.ToString(), "two")],
        contentType));

    Assert.Equal(2, exception.Errors.Count());
    Assert.All(exception.Errors, error => Assert.IsType<UndefinedFieldFailure>(error));
  }

  [Fact(DisplayName = "ToDictionary: field unique names are case-sensitive.")]
  public void Given_DifferentCasing_When_ToDictionary_Then_ValidationException()
  {
    FieldDefinition field = new FieldDefinitionBuilder().WithUniqueName("Title").Build();
    ContentType contentType = new ContentTypeBuilder().WithUniqueName("Article").Build();
    contentType.SetField(field);

    FluentValidation.ValidationException exception = Assert.Throws<FluentValidation.ValidationException>(
      () => FieldHelper.ToDictionary([new("title", "value")], contentType));

    Assert.IsType<UndefinedFieldFailure>(Assert.Single(exception.Errors));
  }

  [Theory(DisplayName = "ToDictionary: it should treat an invalid field key as undefined.")]
  [InlineData(" ")]
  [InlineData("1-invalid")]
  public void Given_InvalidFieldKey_When_ToDictionary_Then_ValidationException(string key)
  {
    ContentType contentType = new ContentTypeBuilder().WithUniqueName("Article").Build();

    FluentValidation.ValidationException exception = Assert.Throws<FluentValidation.ValidationException>(
      () => FieldHelper.ToDictionary([new(key, "value")], contentType));

    Assert.IsType<UndefinedFieldFailure>(Assert.Single(exception.Errors));
  }

  [Theory(DisplayName = "ToDictionary: it should reject a blank field value.")]
  [InlineData("")]
  [InlineData("   ")]
  public void Given_BlankFieldValue_When_ToDictionary_Then_ValidationException(string value)
  {
    FieldDefinition field = new FieldDefinitionBuilder().WithUniqueName("Title").Build();
    ContentType contentType = new ContentTypeBuilder().WithUniqueName("Article").Build();
    contentType.SetField(field);

    Assert.Throws<FluentValidation.ValidationException>(
      () => FieldHelper.ToDictionary([new(field.UniqueName.Value, value)], contentType));
  }
}
