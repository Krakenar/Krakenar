using FluentValidation.Results;
using Krakenar.Contracts.Fields;
using Krakenar.Contracts.Fields.Settings;
using Krakenar.Core.Settings;

namespace Krakenar.Core.Fields.Validators;

[Trait(Traits.Category, Categories.Unit)]
public class UpdateFieldTypeValidatorTests
{
  private readonly UniqueNameSettings _uniqueNameSettings = new();

  [Fact(DisplayName = "Validate: it should succeed when optional fields are omitted.")]
  public void Given_EmptyPayload_When_Validate_Then_Valid()
  {
    UpdateFieldTypeValidator validator = new(_uniqueNameSettings, DataType.String);

    ValidationResult result = validator.Validate(new UpdateFieldTypePayload());

    Assert.True(result.IsValid);
  }

  [Fact(DisplayName = "Validate: it should succeed for matching settings and reject mismatched settings.")]
  public void Given_Settings_When_Validate_Then_MatchDataType()
  {
    UpdateFieldTypeValidator validator = new(_uniqueNameSettings, DataType.Number);

    ValidationResult matching = validator.Validate(new UpdateFieldTypePayload
    {
      Number = new NumberSettingsDto(0, 10, 1)
    });
    ValidationResult mismatch = validator.Validate(new UpdateFieldTypePayload
    {
      Boolean = new BooleanSettingsDto()
    });

    Assert.True(matching.IsValid);
    Assert.False(mismatch.IsValid);
    Assert.Contains(mismatch.Errors, e => e.PropertyName == nameof(UpdateFieldTypePayload.Boolean));
  }

  [Fact(DisplayName = "Validate: it should fail when UniqueName exceeds MaximumLength.")]
  public void Given_OverMaxUniqueName_When_Validate_Then_Invalid()
  {
    UpdateFieldTypeValidator validator = new(_uniqueNameSettings, DataType.Tags);
    UpdateFieldTypePayload payload = new() { UniqueName = new string('a', UniqueName.MaximumLength + 1) };

    ValidationResult result = validator.Validate(payload);

    Assert.False(result.IsValid);
    Assert.Contains(result.Errors, e => e.PropertyName == nameof(UpdateFieldTypePayload.UniqueName) && e.ErrorCode == "MaximumLengthValidator");
  }
}
