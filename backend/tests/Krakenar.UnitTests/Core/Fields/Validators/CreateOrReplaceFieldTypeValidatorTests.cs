using FluentValidation.Results;
using Krakenar.Contracts.Fields;
using Krakenar.Contracts.Fields.Settings;
using Krakenar.Core.Fields.Settings;
using Krakenar.Core.Settings;

namespace Krakenar.Core.Fields.Validators;

[Trait(Traits.Category, Categories.Unit)]
public class CreateOrReplaceFieldTypeValidatorTests
{
  private readonly UniqueNameSettings _uniqueNameSettings = new();
  private readonly CreateOrReplaceFieldTypeValidator _validator;

  public CreateOrReplaceFieldTypeValidatorTests()
  {
    _validator = new(_uniqueNameSettings);
  }

  [Fact(DisplayName = "Validate: it should succeed for a valid create payload at maximum length boundaries.")]
  public void Given_ValidCreatePayloadAtMaxLengths_When_Validate_Then_Valid()
  {
    CreateOrReplaceFieldTypePayload payload = new()
    {
      UniqueName = new string('a', UniqueName.MaximumLength),
      DisplayName = new string('b', DisplayName.MaximumLength),
      Description = "Description",
      String = new StringSettingsDto(1, UniqueName.MaximumLength, "^[a-z]+$")
    };

    ValidationResult result = _validator.Validate(payload);

    Assert.True(result.IsValid);
  }

  [Fact(DisplayName = "Validate: it should fail when UniqueName is empty or exceeds MaximumLength.")]
  public void Given_InvalidUniqueName_When_Validate_Then_Invalid()
  {
    CreateOrReplaceFieldTypePayload empty = new("") { Boolean = new BooleanSettingsDto() };
    CreateOrReplaceFieldTypePayload overMax = new(new string('a', UniqueName.MaximumLength + 1)) { Boolean = new BooleanSettingsDto() };

    Assert.False(_validator.Validate(empty).IsValid);
    ValidationResult overResult = _validator.Validate(overMax);
    Assert.False(overResult.IsValid);
    Assert.Contains(overResult.Errors, e => e.PropertyName == nameof(CreateOrReplaceFieldTypePayload.UniqueName) && e.ErrorCode == "MaximumLengthValidator");
  }

  [Fact(DisplayName = "Validate: it should fail when create payload does not provide exactly one settings property.")]
  public void Given_MissingOrMultipleSettings_When_Validate_Then_DataTypeValidatorError()
  {
    ValidationResult missing = _validator.Validate(new CreateOrReplaceFieldTypePayload("Skills"));
    ValidationResult multiple = _validator.Validate(new CreateOrReplaceFieldTypePayload("Skills")
    {
      Boolean = new BooleanSettingsDto(),
      Tags = new TagsSettingsDto()
    });

    Assert.Contains(missing.Errors, e => e.ErrorCode == "DataTypeValidator");
    Assert.Contains(multiple.Errors, e => e.ErrorCode == "DataTypeValidator");
  }

  [Fact(DisplayName = "Validate(FieldType): it should require matching settings when replacing an existing field type.")]
  public void Given_ExistingFieldType_When_ValidateWithMismatchedSettings_Then_Invalid()
  {
    FieldType fieldType = new(FieldTypeId.NewId(null), new UniqueName(_uniqueNameSettings, "Skills"), new BooleanSettings());
    CreateOrReplaceFieldTypeValidator validator = new(fieldType);

    CreateOrReplaceFieldTypePayload matching = new("Skills") { Boolean = new BooleanSettingsDto() };
    CreateOrReplaceFieldTypePayload mismatched = new("Skills") { Tags = new TagsSettingsDto() };

    Assert.True(validator.Validate(matching).IsValid);

    ValidationResult result = validator.Validate(mismatched);
    Assert.False(result.IsValid);
    Assert.Contains(result.Errors, e => e.PropertyName == nameof(CreateOrReplaceFieldTypePayload.Boolean) && e.ErrorCode == "NotNullValidator");
    Assert.Contains(result.Errors, e => e.PropertyName == nameof(CreateOrReplaceFieldTypePayload.Tags) && e.ErrorCode == "NullValidator");
  }
}
