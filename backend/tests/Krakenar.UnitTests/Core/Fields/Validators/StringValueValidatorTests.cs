using FluentValidation.Results;
using Krakenar.Builders;
using Krakenar.Contracts.Fields.Settings;
using Krakenar.Core.Fields.Settings;

namespace Krakenar.Core.Fields.Validators;

[Trait(Traits.Category, Categories.Unit)]
public class StringValueValidatorTests
{
  private readonly CancellationToken _cancellationToken;
  private readonly FieldDefinition _field = new FieldDefinitionBuilder().WithUniqueName("Title").Build();
  private readonly StringSettings _settings = new(minimumLength: 3, maximumLength: 5, pattern: "^[a-z]+$");
  private readonly StringValueValidator _validator;

  public StringValueValidatorTests()
  {
    _cancellationToken = default;
    _validator = new(_field, _settings);
  }

  [Fact(DisplayName = "ValidateAsync: it should succeed at exact length boundaries with a matching pattern.")]
  public async Task Given_ValidBoundaryValue_When_ValidateAsync_Then_Valid()
  {
    ValidationResult result = await _validator.ValidateAsync(new FieldValue("abc"), _cancellationToken);

    Assert.True(result.IsValid);
  }

  [Fact(DisplayName = "ValidateAsync: it should fail when the value is shorter than MinimumLength.")]
  public async Task Given_TooShort_When_ValidateAsync_Then_MinimumLengthValidator()
  {
    FieldValue fieldValue = new("ab");

    ValidationFailure failure = Assert.Single((await _validator.ValidateAsync(fieldValue, _cancellationToken)).Errors);

    Assert.Equal("MinimumLengthValidator", failure.ErrorCode);
    Assert.Equal("FieldValues", failure.PropertyName);
    Assert.Equal(fieldValue.Value, failure.AttemptedValue);
    AssertSettingsState(failure);
  }

  [Fact(DisplayName = "ValidateAsync: it should fail when the value is longer than MaximumLength.")]
  public async Task Given_TooLong_When_ValidateAsync_Then_MaximumLengthValidator()
  {
    FieldValue fieldValue = new("abcdef");

    ValidationFailure failure = Assert.Single((await _validator.ValidateAsync(fieldValue, _cancellationToken)).Errors);

    Assert.Equal("MaximumLengthValidator", failure.ErrorCode);
    Assert.Equal(fieldValue.Value, failure.AttemptedValue);
    AssertSettingsState(failure);
  }

  [Fact(DisplayName = "ValidateAsync: it should fail when the value does not match the pattern.")]
  public async Task Given_PatternMismatch_When_ValidateAsync_Then_RegularExpressionValidator()
  {
    FieldValue fieldValue = new("ABC");

    ValidationFailure failure = Assert.Single((await _validator.ValidateAsync(fieldValue, _cancellationToken)).Errors);

    Assert.Equal("RegularExpressionValidator", failure.ErrorCode);
    Assert.Equal(fieldValue.Value, failure.AttemptedValue);
    AssertSettingsState(failure);
  }

  [Fact(DisplayName = "ValidateAsync: it should succeed when no length or pattern constraints are set.")]
  public async Task Given_UnconstrainedSettings_When_ValidateAsync_Then_Valid()
  {
    StringValueValidator validator = new(_field, new StringSettings());

    ValidationResult result = await validator.ValidateAsync(new FieldValue("Anything 123!"), _cancellationToken);

    Assert.True(result.IsValid);
  }

  private void AssertSettingsState(ValidationFailure failure)
  {
    FieldSettingsState<IStringSettings> state = Assert.IsType<FieldSettingsState<IStringSettings>>(failure.CustomState);
    Assert.Equal(_field.Id, state.Id);
    Assert.Equal(_field.UniqueName.Value, state.Name);
    Assert.Same(_settings, state.Settings);
  }
}
