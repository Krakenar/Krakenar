using FluentValidation.Results;
using Krakenar.Builders;
using Krakenar.Core.Fields.Settings;

namespace Krakenar.Core.Fields.Validators;

[Trait(Traits.Category, Categories.Unit)]
public class SelectValueValidatorTests
{
  private readonly CancellationToken _cancellationToken;
  private readonly FieldDefinition _field = new FieldDefinitionBuilder().WithUniqueName("Color").Build();
  private readonly SelectSettings _settings = new(
  [
    new SelectOption("Red", "red"),
    new SelectOption("Blue", "blue")
  ]);
  private readonly SelectValueValidator _validator;

  public SelectValueValidatorTests()
  {
    _cancellationToken = default;
    _validator = new(_field, _settings);
  }

  [Fact(DisplayName = "ValidateAsync: it should succeed for an allowed option.")]
  public async Task Given_AllowedOption_When_ValidateAsync_Then_Valid()
  {
    Assert.True((await _validator.ValidateAsync(new FieldValue("""["red"]"""), _cancellationToken)).IsValid);
  }

  [Fact(DisplayName = "ValidateAsync: it should fail when the payload is not a non-empty JSON string array.")]
  public async Task Given_InvalidPayload_When_ValidateAsync_Then_SelectValueValidator()
  {
    FieldValue fieldValue = new("[]");

    ValidationFailure failure = Assert.Single((await _validator.ValidateAsync(fieldValue, _cancellationToken)).Errors);

    Assert.Equal(nameof(SelectValueValidator), failure.ErrorCode);
    Assert.Equal("FieldValues", failure.PropertyName);
    Assert.Equal(fieldValue.Value, failure.AttemptedValue);
    FieldSettingsState<SelectSettings> state = Assert.IsType<FieldSettingsState<SelectSettings>>(failure.CustomState);
    Assert.Equal(_field.Id, state.Id);
    Assert.Equal(_field.UniqueName.Value, state.Name);
  }

  [Fact(DisplayName = "ValidateAsync: it should fail when multiple options are selected and IsMultiple is false.")]
  public async Task Given_MultipleWithoutIsMultiple_When_ValidateAsync_Then_MultipleValidator()
  {
    FieldValue fieldValue = new("""["red","blue"]""");

    ValidationFailure failure = Assert.Single((await _validator.ValidateAsync(fieldValue, _cancellationToken)).Errors);

    Assert.Equal("MultipleValidator", failure.ErrorCode);
    Assert.Equal(fieldValue.Value, failure.AttemptedValue);
  }

  [Fact(DisplayName = "ValidateAsync: it should fail when an option is not allowed.")]
  public async Task Given_UnknownOption_When_ValidateAsync_Then_OptionValidator()
  {
    FieldValue fieldValue = new("""["green"]""");

    ValidationFailure failure = Assert.Single((await _validator.ValidateAsync(fieldValue, _cancellationToken)).Errors);

    Assert.Equal("OptionValidator", failure.ErrorCode);
    Assert.Equal("FieldValues", failure.PropertyName);
    Assert.Equal(fieldValue.Value, failure.AttemptedValue);
    SelectOptionState state = Assert.IsType<SelectOptionState>(failure.CustomState);
    Assert.Equal(_field.Id, state.Id);
    Assert.Equal(_field.UniqueName.Value, state.Name);
    Assert.Equal("green", state.InvalidOption);
    Assert.Same(_settings, state.Settings);
  }

  [Fact(DisplayName = "ValidateAsync: it should allow multiple options when IsMultiple is true.")]
  public async Task Given_MultipleAllowed_When_ValidateAsync_Then_Valid()
  {
    SelectValueValidator validator = new(_field, new SelectSettings(
    [
      new SelectOption("Red", "red"),
      new SelectOption("Blue", "blue")
    ], isMultiple: true));

    Assert.True((await validator.ValidateAsync(new FieldValue("""["red","blue"]"""), _cancellationToken)).IsValid);
  }
}
