using FluentValidation.Results;
using Krakenar.Builders;
using Krakenar.Contracts.Fields.Settings;
using Krakenar.Core.Fields.Settings;

namespace Krakenar.Core.Fields.Validators;

[Trait(Traits.Category, Categories.Unit)]
public class TagsValueValidatorTests
{
  private readonly CancellationToken _cancellationToken;
  private readonly FieldDefinition _field = new FieldDefinitionBuilder().WithUniqueName("Tags").Build();
  private readonly TagsSettings _settings = new();
  private readonly TagsValueValidator _validator;

  public TagsValueValidatorTests()
  {
    _cancellationToken = default;
    _validator = new(_field, _settings);
  }

  [Fact(DisplayName = "ValidateAsync: it should succeed for a non-empty JSON string array.")]
  public async Task Given_ValidTags_When_ValidateAsync_Then_Valid()
  {
    Assert.True((await _validator.ValidateAsync(new FieldValue("""["cms","dotnet"]"""), _cancellationToken)).IsValid);
  }

  [Theory(DisplayName = "ValidateAsync: it should fail for invalid or empty tag payloads.")]
  [InlineData("[]")]
  [InlineData("null")]
  [InlineData("{")]
  [InlineData("\"tag\"")]
  public async Task Given_InvalidTags_When_ValidateAsync_Then_TagsValueValidator(string value)
  {
    FieldValue fieldValue = new(value);

    ValidationFailure failure = Assert.Single((await _validator.ValidateAsync(fieldValue, _cancellationToken)).Errors);

    Assert.Equal(nameof(TagsValueValidator), failure.ErrorCode);
    Assert.Equal("FieldValues", failure.PropertyName);
    Assert.Equal(fieldValue.Value, failure.AttemptedValue);
    FieldSettingsState<ITagsSettings> state = Assert.IsType<FieldSettingsState<ITagsSettings>>(failure.CustomState);
    Assert.Equal(_field.Id, state.Id);
    Assert.Equal(_field.UniqueName.Value, state.Name);
    Assert.Same(_settings, state.Settings);
  }
}
