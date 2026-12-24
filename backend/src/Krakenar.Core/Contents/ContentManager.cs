using FluentValidation;
using FluentValidation.Results;
using Krakenar.Core.Contents.Events;
using Krakenar.Core.Fields;
using Krakenar.Core.Fields.Validators;
using Krakenar.Core.Localization;

namespace Krakenar.Core.Contents;

public interface IContentManager
{
  Task<ContentType> FindAsync(string idOrUniqueName, string propertyName, CancellationToken cancellationToken = default);
  Task SaveAsync(ContentType contentType, CancellationToken cancellationToken = default);
  Task SaveAsync(Content content, ContentType? contentType = null, CancellationToken cancellationToken = default);
}

public class ContentManager : IContentManager
{
  protected virtual IApplicationContext ApplicationContext { get; }
  protected virtual IContentQuerier ContentQuerier { get; }
  protected virtual IContentRepository ContentRepository { get; }
  protected virtual IContentTypeQuerier ContentTypeQuerier { get; }
  protected virtual IContentTypeRepository ContentTypeRepository { get; }
  protected virtual IFieldTypeRepository FieldTypeRepository { get; }
  protected virtual IFieldValueValidatorFactory FieldValueValidatorFactory { get; }

  public ContentManager(
    IApplicationContext applicationContext,
    IContentQuerier contentQuerier,
    IContentRepository contentRepository,
    IContentTypeQuerier contentTypeQuerier,
    IContentTypeRepository contentTypeRepository,
    IFieldTypeRepository fieldTypeRepository,
    IFieldValueValidatorFactory fieldValueValidatorFactory)
  {
    ApplicationContext = applicationContext;
    ContentQuerier = contentQuerier;
    ContentRepository = contentRepository;
    ContentTypeQuerier = contentTypeQuerier;
    ContentTypeRepository = contentTypeRepository;
    FieldTypeRepository = fieldTypeRepository;
    FieldValueValidatorFactory = fieldValueValidatorFactory;
  }

  public virtual async Task<ContentType> FindAsync(string idOrUniqueName, string propertyName, CancellationToken cancellationToken)
  {
    if (Guid.TryParse(idOrUniqueName, out Guid entityId))
    {
      ContentTypeId contentTypeId = new(ApplicationContext.RealmId, entityId);
      ContentType? contentType = await ContentTypeRepository.LoadAsync(contentTypeId, cancellationToken);
      if (contentType is not null)
      {
        return contentType;
      }
    }

    return await ContentTypeRepository.LoadAsync(idOrUniqueName, cancellationToken)
      ?? throw new EntityNotFoundException(ApplicationContext.RealmId, ContentType.EntityType, idOrUniqueName, propertyName);
  }

  public virtual async Task SaveAsync(ContentType contentType, CancellationToken cancellationToken)
  {
    if (contentType.Changes.Any(change => change is ContentTypeCreated || change is ContentTypeUniqueNameChanged))
    {
      ContentTypeId? conflictId = await ContentTypeQuerier.FindIdAsync(contentType.UniqueName.Value, cancellationToken);
      if (conflictId is not null && !Equals(conflictId, contentType.Id))
      {
        throw new UniqueNameAlreadyUsedException(contentType, conflictId);
      }
    }

    await ContentTypeRepository.SaveAsync(contentType, cancellationToken);
  }

  public virtual async Task SaveAsync(Content content, ContentType? contentType = null, CancellationToken cancellationToken = default)
  {
    HashSet<LanguageId?> languageIds = [];
    foreach (DomainEvent change in content.Changes)
    {
      switch (change)
      {
        case ContentCreated:
          languageIds.Add(null);
          break;
        case ContentLocaleChanged localeChanged:
          languageIds.Add(localeChanged.LanguageId);
          break;
        case ContentLocalePublished localePublished:
          languageIds.Add(localePublished.LanguageId);
          break;
        case ContentLocaleRemoved localeRemoved:
          languageIds.Remove(localeRemoved.LanguageId);
          break;
      }
    }

    if (languageIds.Count > 0)
    {
      contentType ??= await ContentTypeRepository.LoadAsync(content.ContentTypeId, cancellationToken)
        ?? throw new InvalidOperationException($"The content type 'Id={content.ContentTypeId}' was not loaded.");

      HashSet<FieldTypeId> fieldTypeIds = contentType.Fields.Select(f => f.FieldTypeId).ToHashSet();
      IReadOnlyDictionary<FieldTypeId, FieldType> fieldTypes = (fieldTypeIds.Count < 1
        ? []
        : (await FieldTypeRepository.LoadAsync(fieldTypeIds, cancellationToken)).ToDictionary(f => f.Id, fieldType => fieldType)).AsReadOnly();

      foreach (LanguageId? languageId in languageIds)
      {
        ContentLocale locale = languageId is null ? content.Invariant : content.FindLocale(languageId);
        ContentId? conflictId = await ContentQuerier.FindIdAsync(content.ContentTypeId, languageId, locale.UniqueName, cancellationToken);
        if (conflictId is not null && !Equals(conflictId, content.Id))
        {
          throw new ContentUniqueNameAlreadyUsedException(content, ContentStatus.Latest, languageId, conflictId, locale.UniqueName);
        }

        bool isPublished = content.GetStatus(languageId) == ContentStatus.Latest;
        if (isPublished)
        {
          conflictId = await ContentQuerier.FindPublishedIdAsync(content.ContentTypeId, languageId, locale.UniqueName, cancellationToken);
          if (conflictId is not null && !Equals(conflictId, content.Id))
          {
            throw new ContentUniqueNameAlreadyUsedException(content, ContentStatus.Published, languageId, conflictId, locale.UniqueName);
          }
        }

        await ValidateAsync(contentType, fieldTypes, content.Id, languageId, locale, isPublished, cancellationToken);
      }
    }

    await ContentRepository.SaveAsync(content, cancellationToken);
  }

  protected virtual async Task ValidateAsync(
    ContentType contentType,
    IReadOnlyDictionary<FieldTypeId, FieldType> fieldTypes,
    ContentId contentId,
    LanguageId? languageId,
    ContentLocale locale,
    bool isPublished,
    CancellationToken cancellationToken)
  {
    bool isInvariant = languageId is null;
    List<ValidationFailure> failures = [];

    if (isPublished) // NOTE(fpion): we only check Required fields when publishing content, not when saving drafts.
    {
      foreach (FieldDefinition fieldDefinition in contentType.Fields)
      {
        if (fieldDefinition.IsRequired && fieldDefinition.IsInvariant == isInvariant && !locale.FieldValues.ContainsKey(fieldDefinition.Id))
        {
          failures.Add(new RequiredFieldFailure(fieldDefinition));
        }
      }
    }

    Dictionary<Guid, FieldValue> uniqueValues = new(capacity: locale.FieldValues.Count);
    foreach (KeyValuePair<Guid, FieldValue> fieldValue in locale.FieldValues)
    {
      FieldDefinition? fieldDefinition = contentType.TryGetField(fieldValue.Key);
      if (fieldDefinition is null)
      {
        failures.Add(new UndefinedFieldFailure(contentType, fieldValue.Key, fieldValue.Value));
      }
      else if (fieldDefinition.IsInvariant != isInvariant)
      {
        failures.Add(new IncompatibleFieldFailure(fieldDefinition, fieldValue.Value));
      }
      else
      {
        FieldType fieldType = fieldTypes[fieldDefinition.FieldTypeId];
        IFieldValueValidator validator = FieldValueValidatorFactory.Create(fieldDefinition, fieldType);
        ValidationResult result = await validator.ValidateAsync(fieldValue.Value, cancellationToken);
        failures.AddRange(result.Errors);

        if (fieldDefinition.IsUnique)
        {
          uniqueValues[fieldDefinition.Id] = fieldValue.Value;
        }
      }
    }

    if (failures.Count > 0)
    {
      throw new ValidationException(failures);
    }

    if (uniqueValues.Count > 0)
    {
      ContentStatus status = isPublished ? ContentStatus.Published : ContentStatus.Latest;
      IReadOnlyCollection<FieldValueConflict> conflicts = await ContentQuerier.FindConflictsAsync(
        contentType.Id,
        contentId,
        languageId,
        status,
        uniqueValues,
        cancellationToken);
      if (conflicts.Count > 0)
      {
        List<FieldConflictFailure> conflictFailures = new(capacity: conflicts.Count);
        foreach (FieldValueConflict conflict in conflicts)
        {
          FieldDefinition fieldDefinition = contentType.FindField(conflict.FieldDefinitionId);
          FieldValue fieldValue = uniqueValues[conflict.FieldDefinitionId];
          conflictFailures.Add(new FieldConflictFailure(fieldDefinition, fieldValue, conflict.ContentId));
        }
        throw new FieldValueConflictException(contentId, languageId, conflictFailures);
      }
    }
  }
}
