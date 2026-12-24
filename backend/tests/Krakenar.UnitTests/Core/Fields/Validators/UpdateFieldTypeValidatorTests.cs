using FluentValidation.Results;
using Krakenar.Contracts.Fields;
using Krakenar.Contracts.Fields.Settings;
using Krakenar.Core.Fields.Settings;
using Krakenar.Core.Settings;

namespace Krakenar.Core.Fields.Validators;

[Trait(Traits.Category, Categories.Unit)]
public class UpdateFieldTypeValidatorTests
{
  private readonly UniqueNameSettings _uniqueNameSettings = new();
  private readonly UpdateFieldTypeValidator _validator;

  public UpdateFieldTypeValidatorTests()
  {
    _validator = new(_uniqueNameSettings);
  }

  [Fact(DisplayName = "Validate: it should succeed when optional fields are omitted.")]
  public void Given_EmptyPayload_When_Validate_Then_Valid()
  {
    ValidationResult result = _validator.Validate(new UpdateFieldTypePayload());

    Assert.True(result.IsValid);
  }

  [Fact(DisplayName = "Validate: it should succeed for valid settings payloads.")]
  public void Given_ValidSettings_When_Validate_Then_Valid()
  {
    ValidationResult result = _validator.Validate(new UpdateFieldTypePayload
    {
      Number = new NumberSettingsDto(0, 10, 1)
    });

    Assert.True(result.IsValid);
  }

  [Fact(DisplayName = "Validate: it should fail when UniqueName exceeds MaximumLength.")]
  public void Given_OverMaxUniqueName_When_Validate_Then_Invalid()
  {
    UpdateFieldTypePayload payload = new() { UniqueName = new string('a', UniqueName.MaximumLength + 1) };

    ValidationResult result = _validator.Validate(payload);

    Assert.False(result.IsValid);
    Assert.Contains(result.Errors, e => e.PropertyName == nameof(UpdateFieldTypePayload.UniqueName) && e.ErrorCode == "MaximumLengthValidator");
  }

  [Fact(DisplayName = "Validate(FieldType): it should reject mismatched settings for an existing field type.")]
  public void Given_ExistingFieldType_When_ValidateMismatchedSettings_Then_Invalid()
  {
    FieldType fieldType = new(FieldTypeId.NewId(null), new UniqueName(_uniqueNameSettings, "Skills"), new NumberSettings(0, 10, 1));
    UpdateFieldTypeValidator validator = new(fieldType);

    UpdateFieldTypePayload matching = new() { Number = new NumberSettingsDto(1, 20, 0.5) };
    UpdateFieldTypePayload mismatched = new() { Boolean = new BooleanSettingsDto() };

    Assert.True(validator.Validate(matching).IsValid);
    Assert.True(validator.Validate(new UpdateFieldTypePayload()).IsValid);

    ValidationResult mismatch = validator.Validate(mismatched);
    Assert.False(mismatch.IsValid);
    Assert.Contains(mismatch.Errors, e => e.PropertyName == nameof(UpdateFieldTypePayload.Boolean) && e.ErrorCode == "NullValidator");
  }
}
