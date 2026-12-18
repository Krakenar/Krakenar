using FluentValidation.Results;
using Krakenar.Contracts.Fields;

namespace Krakenar.Core.Fields.Validators;

[Trait(Traits.Category, Categories.Unit)]
public class CreateOrReplaceFieldDefinitionValidatorTests
{
  private readonly CreateOrReplaceFieldDefinitionValidator _validator = new();

  [Fact(DisplayName = "Validate: it should succeed for a valid payload at maximum length boundaries.")]
  public void Given_ValidPayloadAtMaxLengths_When_Validate_Then_Valid()
  {
    CreateOrReplaceFieldDefinitionPayload payload = new()
    {
      FieldType = Guid.NewGuid().ToString(),
      UniqueName = new string('a', Identifier.MaximumLength),
      DisplayName = new string('b', DisplayName.MaximumLength),
      Description = "Description",
      Placeholder = new string('c', Placeholder.MaximumLength),
      IsInvariant = true,
      IsRequired = true,
      IsIndexed = true,
      IsUnique = true
    };

    Assert.True(_validator.Validate(payload).IsValid);
  }

  [Fact(DisplayName = "Validate: it should fail when FieldType is empty.")]
  public void Given_EmptyFieldType_When_Validate_Then_Invalid()
  {
    CreateOrReplaceFieldDefinitionPayload payload = new(string.Empty, "Title");

    ValidationResult result = _validator.Validate(payload);

    Assert.False(result.IsValid);
    Assert.Contains(result.Errors, e => e.PropertyName == nameof(CreateOrReplaceFieldDefinitionPayload.FieldType) && e.ErrorCode == "NotEmptyValidator");
  }

  [Fact(DisplayName = "Validate: it should fail when UniqueName is empty or invalid.")]
  public void Given_InvalidUniqueName_When_Validate_Then_Invalid()
  {
    CreateOrReplaceFieldDefinitionPayload empty = new("string", "");
    CreateOrReplaceFieldDefinitionPayload invalid = new("string", "1Title");
    CreateOrReplaceFieldDefinitionPayload overMax = new("string", new string('a', Identifier.MaximumLength + 1));

    Assert.False(_validator.Validate(empty).IsValid);
    Assert.Contains(_validator.Validate(invalid).Errors, e => e.ErrorCode == "IdentifierValidator");
    Assert.Contains(_validator.Validate(overMax).Errors, e => e.ErrorCode == "MaximumLengthValidator");
  }

  [Fact(DisplayName = "Validate: it should fail when optional strings exceed maximum lengths.")]
  public void Given_InvalidOptionalStrings_When_Validate_Then_Invalid()
  {
    CreateOrReplaceFieldDefinitionPayload payload = new("string", "Title")
    {
      DisplayName = new string('a', DisplayName.MaximumLength + 1),
      Placeholder = new string('b', Placeholder.MaximumLength + 1)
    };

    ValidationResult result = _validator.Validate(payload);

    Assert.False(result.IsValid);
    Assert.Contains(result.Errors, e => e.PropertyName == nameof(CreateOrReplaceFieldDefinitionPayload.DisplayName) && e.ErrorCode == "MaximumLengthValidator");
    Assert.Contains(result.Errors, e => e.PropertyName == nameof(CreateOrReplaceFieldDefinitionPayload.Placeholder) && e.ErrorCode == "MaximumLengthValidator");
  }

  [Fact(DisplayName = "Validate: it should allow a variant field definition payload.")]
  public void Given_VariantFieldDefinition_When_Validate_Then_Valid()
  {
    CreateOrReplaceFieldDefinitionPayload payload = new("string", "Locale")
    {
      IsInvariant = false
    };

    Assert.True(_validator.Validate(payload).IsValid);
  }
}
