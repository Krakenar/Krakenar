using FluentValidation.Results;
using Krakenar.Contracts.Fields.Settings;
using Krakenar.Core.Contents;

namespace Krakenar.Core.Fields.Validators;

public sealed class RelatedContentValueValidator : IFieldValueValidator
{
  private readonly IContentQuerier _contentQuerier;
  private readonly IRelatedContentSettings _settings;

  public RelatedContentValueValidator(IContentQuerier contentQuerier, IRelatedContentSettings settings)
  {
    _contentQuerier = contentQuerier;
    _settings = settings;
  }

  public async Task<ValidationResult> ValidateAsync(FieldValue fieldValue, string propertyName, CancellationToken cancellationToken)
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
      ValidationFailure failure = new(propertyName, "The value must be a JSON-serialized non-empty content ID array.", attemptedValue)
      {
        ErrorCode = nameof(RelatedContentValueValidator)
      };
      return new ValidationResult([failure]);
    }
    else if (contentIds.Count > 1 && !_settings.IsMultiple)
    {
      ValidationFailure failure = new(propertyName, "Only one content may be selected.", attemptedValue)
      {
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
        ValidationFailure failure = new(propertyName, "The content was not found.", contentId)
        {
          CustomState = new { AttemptedValue = contentId }, // TODO(fpion): typed object
          ErrorCode = "ContentValidator"
        };
        failures.Add(failure);
      }
      else if (contentTypeId != expectedContentTypeId)
      {
        string errorMessage = $"The content type 'Id={contentTypeId}' does not match the expected content type 'Id={expectedContentTypeId}'.";
        ValidationFailure failure = new(propertyName, errorMessage, contentId)
        {
          CustomState = new
          {
            AttemptedValue = contentId,
            ExpectedContentTypeId = expectedContentTypeId,
            ActualContentTypeId = contentTypeId
          }, // TODO(fpion): typed object
          ErrorCode = "ContentTypeValidator"
        };
        failures.Add(failure);
      }
    }

    return new ValidationResult(failures);
  }
}
