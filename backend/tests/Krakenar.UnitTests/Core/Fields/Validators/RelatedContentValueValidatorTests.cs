using FluentValidation.Results;
using Krakenar.Builders;
using Krakenar.Contracts.Fields.Settings;
using Krakenar.Core.Contents;
using Krakenar.Core.Fields.Settings;
using Moq;

namespace Krakenar.Core.Fields.Validators;

[Trait(Traits.Category, Categories.Unit)]
public class RelatedContentValueValidatorTests
{
  private readonly CancellationToken _cancellationToken;
  private readonly Guid _expectedContentTypeId = Guid.NewGuid();
  private readonly FieldDefinition _field = new FieldDefinitionBuilder().WithUniqueName("Author").Build();
  private readonly Mock<IContentQuerier> _contentQuerier = new();
  private readonly RelatedContentSettings _settings;
  private readonly RelatedContentValueValidator _validator;

  public RelatedContentValueValidatorTests()
  {
    _cancellationToken = default;
    _settings = new(_expectedContentTypeId);
    _validator = new(_contentQuerier.Object, _field, _settings);
  }

  [Fact(DisplayName = "ValidateAsync: it should succeed when the related content exists with the expected type.")]
  public async Task Given_MatchingContent_When_ValidateAsync_Then_Valid()
  {
    Guid contentId = Guid.NewGuid();
    _contentQuerier.Setup(x => x.FindContentTypeIdsAsync(It.IsAny<IEnumerable<Guid>>(), _cancellationToken))
      .ReturnsAsync(new Dictionary<Guid, Guid> { [contentId] = _expectedContentTypeId }.AsReadOnly());

    ValidationResult result = await _validator.ValidateAsync(new FieldValue($"[\"{contentId}\"]"), _cancellationToken);

    Assert.True(result.IsValid);
  }

  [Fact(DisplayName = "ValidateAsync: it should fail when the payload is not a non-empty content ID array.")]
  public async Task Given_InvalidPayload_When_ValidateAsync_Then_RelatedContentValueValidator()
  {
    FieldValue fieldValue = new("[]");

    ValidationFailure failure = Assert.Single((await _validator.ValidateAsync(fieldValue, _cancellationToken)).Errors);

    Assert.Equal(nameof(RelatedContentValueValidator), failure.ErrorCode);
    Assert.Equal("FieldValues", failure.PropertyName);
    Assert.Equal(fieldValue.Value, failure.AttemptedValue);
    FieldSettingsState<IRelatedContentSettings> state = Assert.IsType<FieldSettingsState<IRelatedContentSettings>>(failure.CustomState);
    Assert.Equal(_field.Id, state.Id);
    Assert.Equal(_field.UniqueName.Value, state.Name);
  }

  [Fact(DisplayName = "ValidateAsync: it should fail when multiple contents are selected and IsMultiple is false.")]
  public async Task Given_MultipleWithoutIsMultiple_When_ValidateAsync_Then_MultipleValidator()
  {
    FieldValue fieldValue = new($"[\"{Guid.NewGuid()}\",\"{Guid.NewGuid()}\"]");

    ValidationFailure failure = Assert.Single((await _validator.ValidateAsync(fieldValue, _cancellationToken)).Errors);

    Assert.Equal("MultipleValidator", failure.ErrorCode);
    Assert.Equal(fieldValue.Value, failure.AttemptedValue);
  }

  [Fact(DisplayName = "ValidateAsync: it should fail when a related content is missing.")]
  public async Task Given_MissingContent_When_ValidateAsync_Then_ContentValidator()
  {
    Guid contentId = Guid.NewGuid();
    FieldValue fieldValue = new($"[\"{contentId}\"]");
    _contentQuerier.Setup(x => x.FindContentTypeIdsAsync(It.IsAny<IEnumerable<Guid>>(), _cancellationToken))
      .ReturnsAsync(new Dictionary<Guid, Guid>().AsReadOnly());

    ValidationFailure failure = Assert.Single((await _validator.ValidateAsync(fieldValue, _cancellationToken)).Errors);

    Assert.Equal("ContentValidator", failure.ErrorCode);
    Assert.Equal("FieldValues", failure.PropertyName);
    Assert.Equal(fieldValue.Value, failure.AttemptedValue);
    RelatedContentNotFoundState state = Assert.IsType<RelatedContentNotFoundState>(failure.CustomState);
    Assert.Equal(_field.Id, state.Id);
    Assert.Equal(_field.UniqueName.Value, state.Name);
    Assert.Equal(contentId, state.RelatedContentId);
    Assert.Same(_settings, state.Settings);
  }

  [Fact(DisplayName = "ValidateAsync: it should fail when the related content type mismatches.")]
  public async Task Given_ContentTypeMismatch_When_ValidateAsync_Then_ContentTypeValidator()
  {
    Guid contentId = Guid.NewGuid();
    Guid actualContentTypeId = Guid.NewGuid();
    FieldValue fieldValue = new($"[\"{contentId}\"]");
    _contentQuerier.Setup(x => x.FindContentTypeIdsAsync(It.IsAny<IEnumerable<Guid>>(), _cancellationToken))
      .ReturnsAsync(new Dictionary<Guid, Guid> { [contentId] = actualContentTypeId }.AsReadOnly());

    ValidationFailure failure = Assert.Single((await _validator.ValidateAsync(fieldValue, _cancellationToken)).Errors);

    Assert.Equal("ContentTypeValidator", failure.ErrorCode);
    Assert.Equal("FieldValues", failure.PropertyName);
    Assert.Equal(fieldValue.Value, failure.AttemptedValue);
    RelatedContentMismatchState state = Assert.IsType<RelatedContentMismatchState>(failure.CustomState);
    Assert.Equal(_field.Id, state.Id);
    Assert.Equal(_field.UniqueName.Value, state.Name);
    Assert.Equal(actualContentTypeId, state.RelatedContentTypeId);
    Assert.Equal(contentId, state.RelatedContentId);
    Assert.Same(_settings, state.Settings);
  }
}
