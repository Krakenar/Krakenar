using FluentValidation.Results;
using Krakenar.Contracts.Fields.Settings;
using Krakenar.Core.Contents;

namespace Krakenar.Core.Fields.Validators;

public sealed class RelatedContentValueValidator : IFieldValueValidator
{
  private readonly IContentQuerier _contentQuerier;
  private readonly FieldSettingsState<IRelatedContentSettings> _customState;
  private readonly IRelatedContentSettings _settings;

  public RelatedContentValueValidator(IContentQuerier contentQuerier, FieldDefinition fieldDefinition, IRelatedContentSettings settings)
  {
    _contentQuerier = contentQuerier;
    _customState = FieldSettingsState<IRelatedContentSettings>.Create(fieldDefinition, settings);
    _settings = settings;
  }

  public async Task<ValidationResult> ValidateAsync(FieldValue fieldValue, CancellationToken cancellationToken)
  {
    string attemptedValue = fieldValue.Value;
    IReadOnlyCollection<Guid>? contentIds = null;
    try
    {
      contentIds = JsonSerializer.Deserialize<IReadOnlyCollection<Guid>>(attemptedValue);
    }
    catch (Exception)
    {
    }
    if (contentIds is null || contentIds.Count < 1)
    {
      ValidationFailure failure = new("FieldValues", "The value must be a JSON-serialized non-empty content ID array.", attemptedValue)
      {
        CustomState = _customState,
        ErrorCode = nameof(RelatedContentValueValidator)
      };
      return new ValidationResult([failure]);
    }
    else if (contentIds.Count > 1 && !_settings.IsMultiple)
    {
      ValidationFailure failure = new("FieldValues", "Only one content may be selected.", attemptedValue)
      {
        CustomState = _customState,
        ErrorCode = "MultipleValidator"
      };
      return new ValidationResult([failure]);
    }

    List<ValidationFailure> failures = new(capacity: contentIds.Count);

    IReadOnlyDictionary<Guid, Guid> contentTypeIds = await _contentQuerier.FindContentTypeIdsAsync(contentIds, cancellationToken);
    Guid expectedContentTypeId = _settings.ContentTypeId;
    foreach (Guid contentId in contentIds)
    {
      if (!contentTypeIds.TryGetValue(contentId, out Guid contentTypeId))
      {
        ValidationFailure failure = new("FieldValues", $"The content 'Id={contentId}' was not found.", attemptedValue)
        {
          CustomState = RelatedContentNotFoundState.Create(_customState, contentId),
          ErrorCode = "ContentValidator"
        };
        failures.Add(failure);
      }
      else if (contentTypeId != expectedContentTypeId)
      {
        ValidationFailure failure = new()
        {
          AttemptedValue = attemptedValue,
          CustomState = RelatedContentMismatchState.Create(_customState, contentTypeId, contentId),
          ErrorCode = "ContentTypeValidator",
          ErrorMessage = $"The content type 'Id={contentTypeId}' does not match the expected content type 'Id={expectedContentTypeId}'.",
          PropertyName = "FieldValues"
        };
        failures.Add(failure);
      }
    }

    return new ValidationResult(failures);
  }
}
