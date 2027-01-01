using FluentValidation.Results;
using Krakenar.Builders;
using Krakenar.Contracts.Fields.Settings;
using Krakenar.Core.Fields.Settings;

namespace Krakenar.Core.Fields.Validators;

[Trait(Traits.Category, Categories.Unit)]
public class DateTimeValueValidatorTests
{
  private readonly CancellationToken _cancellationToken;
  private readonly FieldDefinition _field = new FieldDefinitionBuilder().WithUniqueName("PublishedOn").Build();
  private readonly DateTimeSettings _settings = new(
    minimumValue: new DateTime(2020, 1, 1, 0, 0, 0, DateTimeKind.Utc),
    maximumValue: new DateTime(2030, 12, 31, 0, 0, 0, DateTimeKind.Utc));
  private readonly DateTimeValueValidator _validator;

  public DateTimeValueValidatorTests()
  {
    _cancellationToken = default;
    _validator = new(_field, _settings);
  }

  [Fact(DisplayName = "ValidateAsync: it should succeed for a DateTime inside the inclusive bounds.")]
  public async Task Given_InRange_When_ValidateAsync_Then_Valid()
  {
    ValidationResult result = await _validator.ValidateAsync(new FieldValue("2026-06-15T12:00:00Z"), _cancellationToken);

    Assert.True(result.IsValid);
  }

  [Fact(DisplayName = "ValidateAsync: it should fail below the minimum.")]
  public async Task Given_BelowMinimum_When_ValidateAsync_Then_GreaterThanOrEqualValidator()
  {
    FieldValue fieldValue = new("2019-12-31T23:59:59Z");

    ValidationFailure failure = Assert.Single((await _validator.ValidateAsync(fieldValue, _cancellationToken)).Errors);

    Assert.Equal("GreaterThanOrEqualValidator", failure.ErrorCode);
    Assert.Equal("FieldValues", failure.PropertyName);
    Assert.Equal(fieldValue.Value, failure.AttemptedValue);
    AssertSettingsState(failure);
  }

  [Fact(DisplayName = "ValidateAsync: it should fail above the maximum.")]
  public async Task Given_AboveMaximum_When_ValidateAsync_Then_LessThanOrEqualValidator()
  {
    FieldValue fieldValue = new("2031-01-01T00:00:00Z");

    ValidationFailure failure = Assert.Single((await _validator.ValidateAsync(fieldValue, _cancellationToken)).Errors);

    Assert.Equal("LessThanOrEqualValidator", failure.ErrorCode);
    Assert.Equal(fieldValue.Value, failure.AttemptedValue);
    AssertSettingsState(failure);
  }

  [Fact(DisplayName = "ValidateAsync: it should fail when the value is not a DateTime.")]
  public async Task Given_InvalidDateTime_When_ValidateAsync_Then_DateTimeValueValidator()
  {
    FieldValue fieldValue = new("not-a-date");

    ValidationFailure failure = Assert.Single((await _validator.ValidateAsync(fieldValue, _cancellationToken)).Errors);

    Assert.Equal(nameof(DateTimeValueValidator), failure.ErrorCode);
    Assert.Equal(fieldValue.Value, failure.AttemptedValue);
    AssertSettingsState(failure);
  }

  private void AssertSettingsState(ValidationFailure failure)
  {
    FieldSettingsState<IDateTimeSettings> state = Assert.IsType<FieldSettingsState<IDateTimeSettings>>(failure.CustomState);
    Assert.Equal(_field.Id, state.Id);
    Assert.Equal(_field.UniqueName.Value, state.Name);
    Assert.Same(_settings, state.Settings);
  }
}
