using Krakenar.Core;
using Krakenar.Core.Contents;
using Krakenar.Core.Contents.Events;
using Krakenar.Core.Localization;
using Krakenar.EntityFrameworkCore.Entities;
using Krakenar.EntityFrameworkCore.Serializers;
using Microsoft.EntityFrameworkCore;

namespace Krakenar.EntityFrameworkCore.Projectors;

internal sealed class ContentEntityProjector : IProjector<ContentId>
{
  private readonly KrakenarContext _database;

  public ContentEntityProjector(KrakenarContext database)
  {
    _database = database;
  }

  public async Task ProjectAsync(ContentId contentId, IEnumerable<DomainEvent> changes, CancellationToken cancellationToken)
  {
    ContentEntity? content = await _database.Contents
      .Include(x => x.Locales).ThenInclude(x => x.Language)
      .Include(x => x.Locales).ThenInclude(x => x.PublishedContent)
      .SingleOrDefaultAsync(x => x.StreamId == contentId.Value, cancellationToken);

    foreach (DomainEvent change in changes.OrderBy(change => change.Version))
    {
      long expectedVersion = change.Version - 1;

      if (change is ContentCreated created)
      {
        if (content is not null)
        {
          throw new InvalidStreamVersionException(content, expectedVersion);
        }

        ContentTypeEntity contentType = await FindContentTypeAsync(created.ContentTypeId, cancellationToken);
        content = new ContentEntity(contentId, contentType, created);
        _database.Contents.Add(content);

        ContentLocaleEntity invariant = content.Locales.Single();
        await UpdateIndexAsync(invariant, ContentStatus.Latest, cancellationToken);
      }
      else if (content is null)
      {
        throw new InvalidStreamVersionException(contentId.Value, expectedVersion);
      }
      else if (content.Version != expectedVersion)
      {
        throw new InvalidStreamVersionException(content, expectedVersion);
      }
      else
      {
        ContentLocaleEntity? locale;
        switch (change)
        {
          case ContentDeleted:
            _database.Contents.Remove(content);
            break;
          case ContentLocaleChanged localeChanged:
            LanguageEntity? language = await FindLanguageAsync(localeChanged.LanguageId, cancellationToken);
            locale = content.Apply(language, localeChanged);
            await UpdateIndexAsync(locale, ContentStatus.Latest, cancellationToken);
            break;
          case ContentLocalePublished localePublished:
            locale = content.Apply(localePublished);
            if (locale is not null)
            {
              await UpdateIndexAsync(locale, ContentStatus.Published, cancellationToken);
            }
            break;
          case ContentLocaleRemoved localeRemoved:
            content.Apply(localeRemoved);
            break;
          case ContentLocaleUnpublished localeUnpublished:
            locale = content.Apply(localeUnpublished);
            if (locale is not null)
            {
              await _database.FieldIndex
                .Where(x => x.ContentLocaleId == locale.ContentLocaleId && x.Status == ContentStatus.Published)
                  .ExecuteDeleteAsync(cancellationToken);
              await _database.UniqueIndex
                .Where(x => x.ContentLocaleId == locale.ContentLocaleId && x.Status == ContentStatus.Published)
                .ExecuteDeleteAsync(cancellationToken);
            }
            break;
          default:
            throw new EventNotSupportedException<ContentEntity>(change);
        }
      }
    }
  }

  private async Task<ContentTypeEntity> FindContentTypeAsync(ContentTypeId contentTypeId, CancellationToken cancellationToken)
  {
    return await _database.ContentTypes.SingleOrDefaultAsync(x => x.StreamId == contentTypeId.Value, cancellationToken)
      ?? throw new InvalidOperationException($"The content type entity 'StreamId={contentTypeId}' was not found.");
  }

  private async Task<LanguageEntity?> FindLanguageAsync(LanguageId? languageId, CancellationToken cancellationToken)
  {
    if (languageId is null)
    {
      return null;
    }

    return await _database.Languages.SingleOrDefaultAsync(x => x.StreamId == languageId.Value, cancellationToken)
      ?? throw new InvalidOperationException($"The language entity 'StreamId={languageId}' was not found.");
  }

  private async Task UpdateIndexAsync(ContentLocaleEntity locale, ContentStatus status, CancellationToken cancellationToken)
  {
    ContentTypeEntity contentType = await _database.ContentTypes.AsNoTracking()
      .Include(x => x.Fields).ThenInclude(x => x.FieldType)
      .SingleOrDefaultAsync(x => x.ContentTypeId == locale.ContentTypeId, cancellationToken)
      ?? throw new InvalidOperationException($"The content type entity 'ContentTypeId={locale.ContentTypeId}' was not found.");

    Dictionary<Guid, FieldTypeEntity> fieldDefinitionTypes = new(capacity: contentType.FieldCount);
    Dictionary<Guid, FieldDefinitionEntity> indexedFieldDefinitions = new(capacity: contentType.FieldCount);
    Dictionary<Guid, FieldDefinitionEntity> uniqueFieldDefinitions = new(capacity: contentType.FieldCount);
    foreach (FieldDefinitionEntity field in contentType.Fields)
    {
      fieldDefinitionTypes[field.Id] = field.FieldType ?? throw new InvalidOperationException("The field type is required.");
      if (field.IsIndexed)
      {
        indexedFieldDefinitions[field.Id] = field;
      }
      if (field.IsUnique)
      {
        uniqueFieldDefinitions[field.Id] = field;
      }
    }

    Dictionary<Guid, string> fieldValues = FieldValuesSerializer.Deserialize(locale.FieldValues);

    Dictionary<Guid, FieldIndexEntity> indexedFields = await _database.FieldIndex
      .Where(x => x.ContentLocaleId == locale.ContentLocaleId && x.Status == status)
      .ToDictionaryAsync(x => x.FieldDefinition!.Id, x => x, cancellationToken);
    Dictionary<Guid, UniqueIndexEntity> uniqueFields = await _database.UniqueIndex
      .Where(x => x.ContentLocaleId == locale.ContentLocaleId && x.Status == status)
      .ToDictionaryAsync(x => x.FieldDefinition!.Id, x => x, cancellationToken);

    foreach (KeyValuePair<Guid, FieldIndexEntity> indexedField in indexedFields)
    {
      if (!indexedFieldDefinitions.ContainsKey(indexedField.Key) || !fieldValues.ContainsKey(indexedField.Key))
      {
        _database.FieldIndex.Remove(indexedField.Value);
      }
    }
    foreach (KeyValuePair<Guid, UniqueIndexEntity> uniqueField in uniqueFields)
    {
      if (!uniqueFieldDefinitions.ContainsKey(uniqueField.Key) || !fieldValues.ContainsKey(uniqueField.Key))
      {
        _database.UniqueIndex.Remove(uniqueField.Value);
      }
    }

    foreach (KeyValuePair<Guid, string> fieldValue in fieldValues)
    {
      if (indexedFieldDefinitions.TryGetValue(fieldValue.Key, out FieldDefinitionEntity? fieldDefinition))
      {
        if (indexedFields.TryGetValue(fieldValue.Key, out FieldIndexEntity? indexedField))
        {
          indexedField.Update(fieldValue.Value);
        }
        else
        {
          FieldTypeEntity fieldType = fieldDefinitionTypes[fieldDefinition.Id];
          indexedField = new FieldIndexEntity(locale, fieldType.FieldTypeId, fieldDefinition.FieldDefinitionId, status, fieldType.DataType, fieldValue.Value);
          indexedFields[fieldValue.Key] = indexedField;
          _database.FieldIndex.Add(indexedField);
        }
      }

      if (uniqueFieldDefinitions.TryGetValue(fieldValue.Key, out fieldDefinition))
      {
        if (uniqueFields.TryGetValue(fieldValue.Key, out UniqueIndexEntity? uniqueField))
        {
          uniqueField.Update(fieldDefinition, fieldValue.Value);
        }
        else
        {
          FieldTypeEntity fieldType = fieldDefinitionTypes[fieldDefinition.Id];
          uniqueField = new UniqueIndexEntity(locale, fieldType.FieldTypeId, fieldDefinition, status, fieldValue.Value);
          uniqueFields[fieldValue.Key] = uniqueField;
          _database.UniqueIndex.Add(uniqueField);
        }
      }
    }
  }
}
