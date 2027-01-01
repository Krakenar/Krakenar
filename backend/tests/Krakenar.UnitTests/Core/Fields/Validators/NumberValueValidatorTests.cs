using FluentValidation.Results;
using Krakenar.Builders;
using Krakenar.Contracts.Fields.Settings;
using Krakenar.Core.Fields.Settings;

namespace Krakenar.Core.Fields.Validators;

[Trait(Traits.Category, Categories.Unit)]
public class NumberValueValidatorTests
{
  private readonly CancellationToken _cancellationToken;
  private readonly FieldDefinition _field = new FieldDefinitionBuilder().WithUniqueName("Score").Build();
  private readonly NumberSettings _settings = new(minimumValue: 1, maximumValue: 10);
  private readonly NumberValueValidator _validator;

  public NumberValueValidatorTests()
  {
    _cancellationToken = default;
    _validator = new(_field, _settings);
  }

  [Theory(DisplayName = "ValidateAsync: it should succeed for numbers inside the inclusive bounds.")]
  [InlineData("1")]
  [InlineData("5.5")]
  [InlineData("10")]
  public async Task Given_InRange_When_ValidateAsync_Then_Valid(string value)
  {
    Assert.True((await _validator.ValidateAsync(new FieldValue(value), _cancellationToken)).IsValid);
  }

  [Fact(DisplayName = "ValidateAsync: it should fail below the minimum.")]
  public async Task Given_BelowMinimum_When_ValidateAsync_Then_GreaterThanOrEqualValidator()
  {
    FieldValue fieldValue = new("0.9");

    ValidationFailure failure = Assert.Single((await _validator.ValidateAsync(fieldValue, _cancellationToken)).Errors);

    Assert.Equal("GreaterThanOrEqualValidator", failure.ErrorCode);
    Assert.Equal("FieldValues", failure.PropertyName);
    Assert.Equal(fieldValue.Value, failure.AttemptedValue);
    AssertSettingsState(failure);
  }

  [Fact(DisplayName = "ValidateAsync: it should fail above the maximum.")]
  public async Task Given_AboveMaximum_When_ValidateAsync_Then_LessThanOrEqualValidator()
  {
    FieldValue fieldValue = new("10.1");

    ValidationFailure failure = Assert.Single((await _validator.ValidateAsync(fieldValue, _cancellationToken)).Errors);

    Assert.Equal("LessThanOrEqualValidator", failure.ErrorCode);
    Assert.Equal(fieldValue.Value, failure.AttemptedValue);
    AssertSettingsState(failure);
  }

  [Fact(DisplayName = "ValidateAsync: it should fail when the value is not a number.")]
  public async Task Given_NotANumber_When_ValidateAsync_Then_NumberValueValidator()
  {
    FieldValue fieldValue = new("NaN-ish");

    ValidationFailure failure = Assert.Single((await _validator.ValidateAsync(fieldValue, _cancellationToken)).Errors);

    Assert.Equal(nameof(NumberValueValidator), failure.ErrorCode);
    Assert.Equal(fieldValue.Value, failure.AttemptedValue);
    AssertSettingsState(failure);
  }

  private void AssertSettingsState(ValidationFailure failure)
  {
    FieldSettingsState<INumberSettings> state = Assert.IsType<FieldSettingsState<INumberSettings>>(failure.CustomState);
    Assert.Equal(_field.Id, state.Id);
    Assert.Equal(_field.UniqueName.Value, state.Name);
    Assert.Same(_settings, state.Settings);
  }
}
