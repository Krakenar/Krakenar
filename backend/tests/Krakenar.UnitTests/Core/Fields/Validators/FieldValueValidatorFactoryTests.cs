using Krakenar.Builders;
using Krakenar.Core.Contents;
using Krakenar.Core.Fields.Settings;
using Moq;

namespace Krakenar.Core.Fields.Validators;

[Trait(Traits.Category, Categories.Unit)]
public class FieldValueValidatorFactoryTests
{
  private readonly FieldValueValidatorFactory _factory = new(new Mock<IContentQuerier>().Object);

  [Fact(DisplayName = "Create: it should create a BooleanValueValidator.")]
  public void Given_Boolean_When_Create_Then_BooleanValueValidator()
  {
    FieldType fieldType = CreateFieldType("Boolean", new BooleanSettings());
    FieldDefinition field = new FieldDefinitionBuilder().WithFieldTypeId(fieldType.Id).WithUniqueName("Flag").Build();

    Assert.IsType<BooleanValueValidator>(_factory.Create(field, fieldType));
  }

  [Fact(DisplayName = "Create: it should create a StringValueValidator.")]
  public void Given_String_When_Create_Then_StringValueValidator()
  {
    FieldType fieldType = CreateFieldType("String", new StringSettings());
    FieldDefinition field = new FieldDefinitionBuilder().WithFieldTypeId(fieldType.Id).WithUniqueName("Title").Build();

    Assert.IsType<StringValueValidator>(_factory.Create(field, fieldType));
  }

  [Fact(DisplayName = "Create: it should create a RelatedContentValueValidator.")]
  public void Given_RelatedContent_When_Create_Then_RelatedContentValueValidator()
  {
    FieldType fieldType = CreateFieldType("Related", new RelatedContentSettings(Guid.NewGuid()));
    FieldDefinition field = new FieldDefinitionBuilder().WithFieldTypeId(fieldType.Id).WithUniqueName("Author").Build();

    Assert.IsType<RelatedContentValueValidator>(_factory.Create(field, fieldType));
  }

  [Fact(DisplayName = "Create: it should throw when the field type does not match the definition.")]
  public void Given_MismatchedFieldType_When_Create_Then_ArgumentException()
  {
    FieldType fieldType = CreateFieldType("Boolean", new BooleanSettings());
    FieldDefinition field = new FieldDefinitionBuilder().WithUniqueName("Flag").Build();

    ArgumentException exception = Assert.Throws<ArgumentException>(() => _factory.Create(field, fieldType));

    Assert.Equal("fieldType", exception.ParamName);
  }

  private static FieldType CreateFieldType(string uniqueName, FieldTypeSettings settings)
    => new(FieldTypeId.NewId(null), TestValues.UniqueName(uniqueName), settings);
}
