using FluentValidation.Results;
using Krakenar.Builders;
using Krakenar.Contracts.Fields.Settings;
using Krakenar.Core.Fields.Settings;

namespace Krakenar.Core.Fields.Validators;

[Trait(Traits.Category, Categories.Unit)]
public class BooleanValueValidatorTests
{
  private readonly CancellationToken _cancellationToken;
  private readonly FieldDefinition _field = new FieldDefinitionBuilder().WithUniqueName("IsFeatured").Build();
  private readonly BooleanSettings _settings = new();
  private readonly BooleanValueValidator _validator;

  public BooleanValueValidatorTests()
  {
    _cancellationToken = default;
    _validator = new(_field, _settings);
  }

  [Theory(DisplayName = "ValidateAsync: it should succeed for valid boolean values.")]
  [InlineData("true")]
  [InlineData("false")]
  [InlineData(" TRUE ")]
  [InlineData("False")]
  public async Task Given_ValidValue_When_ValidateAsync_Then_Valid(string value)
  {
    ValidationResult result = await _validator.ValidateAsync(new FieldValue(value), _cancellationToken);

    Assert.True(result.IsValid);
  }

  [Fact(DisplayName = "ValidateAsync: it should fail when the value is not a boolean.")]
  public async Task Given_InvalidValue_When_ValidateAsync_Then_Failure()
  {
    FieldValue fieldValue = new("maybe");

    ValidationResult result = await _validator.ValidateAsync(fieldValue, _cancellationToken);

    ValidationFailure failure = Assert.Single(result.Errors);
    Assert.Equal(nameof(BooleanValueValidator), failure.ErrorCode);
    Assert.Equal("FieldValues", failure.PropertyName);
    Assert.Equal(fieldValue.Value, failure.AttemptedValue);
    FieldSettingsState<IBooleanSettings> state = Assert.IsType<FieldSettingsState<IBooleanSettings>>(failure.CustomState);
    Assert.Equal(_field.Id, state.Id);
    Assert.Equal(_field.UniqueName.Value, state.Name);
    Assert.Same(_settings, state.Settings);
  }
}
