using FluentValidation.Results;
using Krakenar.Contracts.Fields;
using Krakenar.Contracts.Fields.Settings;
using Krakenar.Core.Settings;

namespace Krakenar.Core.Fields.Validators;

[Trait(Traits.Category, Categories.Unit)]
public class CreateOrReplaceFieldTypeValidatorTests
{
  private readonly UniqueNameSettings _uniqueNameSettings = new();

  [Fact(DisplayName = "Validate: it should succeed for a valid create payload at maximum length boundaries.")]
  public void Given_ValidCreatePayloadAtMaxLengths_When_Validate_Then_Valid()
  {
    CreateOrReplaceFieldTypeValidator validator = new(_uniqueNameSettings);
    CreateOrReplaceFieldTypePayload payload = new()
    {
      UniqueName = new string('a', UniqueName.MaximumLength),
      DisplayName = new string('b', DisplayName.MaximumLength),
      Description = "Description",
      String = new StringSettingsDto(1, UniqueName.MaximumLength, "^[a-z]+$")
    };

    ValidationResult result = validator.Validate(payload);

    Assert.True(result.IsValid);
  }

  [Fact(DisplayName = "Validate: it should fail when UniqueName is empty or exceeds MaximumLength.")]
  public void Given_InvalidUniqueName_When_Validate_Then_Invalid()
  {
    CreateOrReplaceFieldTypeValidator validator = new(_uniqueNameSettings);
    CreateOrReplaceFieldTypePayload empty = new("") { Boolean = new BooleanSettingsDto() };
    CreateOrReplaceFieldTypePayload overMax = new(new string('a', UniqueName.MaximumLength + 1)) { Boolean = new BooleanSettingsDto() };

    Assert.False(validator.Validate(empty).IsValid);
    ValidationResult overResult = validator.Validate(overMax);
    Assert.False(overResult.IsValid);
    Assert.Contains(overResult.Errors, e => e.PropertyName == nameof(CreateOrReplaceFieldTypePayload.UniqueName) && e.ErrorCode == "MaximumLengthValidator");
  }

  [Fact(DisplayName = "Validate: it should fail when create payload does not provide exactly one settings property.")]
  public void Given_MissingOrMultipleSettings_When_Validate_Then_Invalid()
  {
    CreateOrReplaceFieldTypeValidator validator = new(_uniqueNameSettings);

    ValidationResult missing = validator.Validate(new CreateOrReplaceFieldTypePayload("Skills"));
    ValidationResult multiple = validator.Validate(new CreateOrReplaceFieldTypePayload("Skills")
    {
      Boolean = new BooleanSettingsDto(),
      Tags = new TagsSettingsDto()
    });

    Assert.Contains(missing.Errors, e => e.ErrorCode == nameof(CreateOrReplaceFieldTypeValidator));
    Assert.Contains(multiple.Errors, e => e.ErrorCode == nameof(CreateOrReplaceFieldTypeValidator));
  }

  [Fact(DisplayName = "Validate: it should require the matching settings property when replacing an existing data type.")]
  public void Given_ReplaceWithWrongSettings_When_Validate_Then_Invalid()
  {
    CreateOrReplaceFieldTypeValidator validator = new(_uniqueNameSettings, DataType.Boolean);
    CreateOrReplaceFieldTypePayload payload = new("Skills") { Tags = new TagsSettingsDto() };

    ValidationResult result = validator.Validate(payload);

    Assert.False(result.IsValid);
    Assert.Contains(result.Errors, e => e.PropertyName == nameof(CreateOrReplaceFieldTypePayload.Boolean));
    Assert.Contains(result.Errors, e => e.PropertyName == nameof(CreateOrReplaceFieldTypePayload.Tags));
  }
}
