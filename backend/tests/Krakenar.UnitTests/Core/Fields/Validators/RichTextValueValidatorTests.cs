using FluentValidation.Results;
using Krakenar.Builders;
using Krakenar.Contracts.Fields.Settings;
using Krakenar.Core.Fields.Settings;
using MediaTypeNames = System.Net.Mime.MediaTypeNames;

namespace Krakenar.Core.Fields.Validators;

[Trait(Traits.Category, Categories.Unit)]
public class RichTextValueValidatorTests
{
  private readonly CancellationToken _cancellationToken;
  private readonly FieldDefinition _field = new FieldDefinitionBuilder().WithUniqueName("Body").Build();
  private readonly RichTextSettings _settings = new(MediaTypeNames.Text.Plain, minimumLength: 2, maximumLength: 4);
  private readonly RichTextValueValidator _validator;

  public RichTextValueValidatorTests()
  {
    _cancellationToken = default;
    _validator = new(_field, _settings);
  }

  [Fact(DisplayName = "ValidateAsync: it should succeed at exact length boundaries.")]
  public async Task Given_ValidLength_When_ValidateAsync_Then_Valid()
  {
    Assert.True((await _validator.ValidateAsync(new FieldValue("ab"), _cancellationToken)).IsValid);
  }

  [Fact(DisplayName = "ValidateAsync: it should fail when shorter than MinimumLength.")]
  public async Task Given_TooShort_When_ValidateAsync_Then_MinimumLengthValidator()
  {
    FieldValue fieldValue = new("a");

    ValidationFailure failure = Assert.Single((await _validator.ValidateAsync(fieldValue, _cancellationToken)).Errors);

    Assert.Equal("MinimumLengthValidator", failure.ErrorCode);
    Assert.Equal("FieldValues", failure.PropertyName);
    Assert.Equal(fieldValue.Value, failure.AttemptedValue);
    AssertSettingsState(failure);
  }

  [Fact(DisplayName = "ValidateAsync: it should fail when longer than MaximumLength.")]
  public async Task Given_TooLong_When_ValidateAsync_Then_MaximumLengthValidator()
  {
    FieldValue fieldValue = new("abcde");

    ValidationFailure failure = Assert.Single((await _validator.ValidateAsync(fieldValue, _cancellationToken)).Errors);

    Assert.Equal("MaximumLengthValidator", failure.ErrorCode);
    Assert.Equal(fieldValue.Value, failure.AttemptedValue);
    AssertSettingsState(failure);
  }

  private void AssertSettingsState(ValidationFailure failure)
  {
    FieldSettingsState<IRichTextSettings> state = Assert.IsType<FieldSettingsState<IRichTextSettings>>(failure.CustomState);
    Assert.Equal(_field.Id, state.Id);
    Assert.Equal(_field.UniqueName.Value, state.Name);
    Assert.Same(_settings, state.Settings);
  }
}
