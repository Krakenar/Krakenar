using FluentValidation.Results;
using Krakenar.Contracts;
using Krakenar.Contracts.Fields;

namespace Krakenar.Core.Fields.Validators;

[Trait(Traits.Category, Categories.Unit)]
public class UpdateFieldDefinitionValidatorTests
{
  private readonly UpdateFieldDefinitionValidator _validator = new();

  [Fact(DisplayName = "Validate: it should succeed for an empty update payload.")]
  public void Given_EmptyPayload_When_Validate_Then_Valid()
  {
    Assert.True(_validator.Validate(new UpdateFieldDefinitionPayload()).IsValid);
  }

  [Fact(DisplayName = "Validate: it should succeed for a valid update payload.")]
  public void Given_ValidPayload_When_Validate_Then_Valid()
  {
    UpdateFieldDefinitionPayload payload = new()
    {
      IsInvariant = true,
      IsRequired = true,
      UniqueName = new string('a', Identifier.MaximumLength),
      DisplayName = new Optional<string>(new string('b', DisplayName.MaximumLength)),
      Description = new Optional<string>("Description"),
      Placeholder = new Optional<string>(new string('c', Placeholder.MaximumLength))
    };

    Assert.True(_validator.Validate(payload).IsValid);
  }

  [Fact(DisplayName = "Validate: it should fail when UniqueName is invalid.")]
  public void Given_InvalidUniqueName_When_Validate_Then_Invalid()
  {
    UpdateFieldDefinitionPayload payload = new() { UniqueName = "1Invalid" };

    ValidationResult result = _validator.Validate(payload);

    Assert.False(result.IsValid);
    Assert.Contains(result.Errors, e => e.ErrorCode == "IdentifierValidator");
  }

  [Fact(DisplayName = "Validate: it should fail when optional strings exceed maximum lengths.")]
  public void Given_InvalidOptionalStrings_When_Validate_Then_Invalid()
  {
    UpdateFieldDefinitionPayload payload = new()
    {
      DisplayName = new Optional<string>(new string('a', DisplayName.MaximumLength + 1)),
      Placeholder = new Optional<string>(new string('b', Placeholder.MaximumLength + 1))
    };

    ValidationResult result = _validator.Validate(payload);

    Assert.False(result.IsValid);
    Assert.Contains(result.Errors, e => e.PropertyName == "DisplayName.Value" && e.ErrorCode == "MaximumLengthValidator");
    Assert.Contains(result.Errors, e => e.PropertyName == "Placeholder.Value" && e.ErrorCode == "MaximumLengthValidator");
  }

  [Fact(DisplayName = "Validate: it should allow clearing optional strings with null values.")]
  public void Given_NullOptionalValues_When_Validate_Then_Valid()
  {
    UpdateFieldDefinitionPayload payload = new()
    {
      DisplayName = new Optional<string>(null),
      Description = new Optional<string>(null),
      Placeholder = new Optional<string>(null)
    };

    Assert.True(_validator.Validate(payload).IsValid);
  }

  [Fact(DisplayName = "Validate: it should allow IsInvariant false without content-type context.")]
  public void Given_IsInvariantFalse_When_Validate_Then_Valid()
  {
    UpdateFieldDefinitionPayload payload = new() { IsInvariant = false };

    Assert.True(_validator.Validate(payload).IsValid);
  }
}
