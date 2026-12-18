using Krakenar.Core;
using Krakenar.Core.Contents;
using Krakenar.Core.Contents.Events;
using Krakenar.Core.Fields;
using Krakenar.EntityFrameworkCore.Entities;
using Microsoft.EntityFrameworkCore;

namespace Krakenar.EntityFrameworkCore.Projectors;

internal sealed class ContentTypeEntityProjector : IProjector<ContentTypeId>
{
  private readonly IApplicationContext _applicationContext;
  private readonly KrakenarContext _database;

  public ContentTypeEntityProjector(IApplicationContext applicationContext, KrakenarContext database)
  {
    _applicationContext = applicationContext;
    _database = database;
  }

  public async Task ProjectAsync(ContentTypeId contentTypeId, IEnumerable<DomainEvent> changes, CancellationToken cancellationToken)
  {
    ContentTypeEntity? contentType = await _database.ContentTypes
      .Include(x => x.Fields)
      .SingleOrDefaultAsync(x => x.StreamId == contentTypeId.Value, cancellationToken);
    foreach (DomainEvent change in changes.OrderBy(change => change.Version))
    {
      long expectedVersion = change.Version - 1;

      if (change is ContentTypeCreated created)
      {
        if (contentType is not null)
        {
          throw new InvalidStreamVersionException(contentType, expectedVersion);
        }

        contentType = new ContentTypeEntity(contentTypeId, _applicationContext.RealmRowId, created);
        _database.ContentTypes.Add(contentType);
      }
      else if (contentType is null)
      {
        throw new InvalidStreamVersionException(contentTypeId.Value, expectedVersion);
      }
      else if (contentType.Version != expectedVersion)
      {
        throw new InvalidStreamVersionException(contentType, expectedVersion);
      }
      else
      {
        switch (change)
        {
          case ContentTypeDeleted:
            _database.ContentTypes.Remove(contentType);
            break;
          case ContentTypeFieldChanged fieldChanged:
            FieldTypeEntity fieldType = await FindFieldTypeAsync(fieldChanged.Field.FieldTypeId, cancellationToken);
            contentType.Apply(fieldType, fieldChanged);
            break;
          case ContentTypeFieldRemoved fieldRemoved:
            contentType.Apply(fieldRemoved);
            break;
          case ContentTypeFieldsSwapped fieldsSwapped:
            contentType.Apply(fieldsSwapped);
            break;
          case ContentTypeUniqueNameChanged uniqueNameChanged:
            contentType.Apply(uniqueNameChanged);
            break;
          case ContentTypeUpdated updated:
            contentType.Apply(updated);
            break;
          default:
            throw new EventNotSupportedException<ContentTypeEntity>(change);
        }
      }
    }
  }

  private async Task<FieldTypeEntity> FindFieldTypeAsync(FieldTypeId fieldTypeId, CancellationToken cancellationToken)
  {
    return await _database.FieldTypes.SingleOrDefaultAsync(x => x.StreamId == fieldTypeId.Value, cancellationToken)
      ?? throw new InvalidOperationException($"The field type entity 'StreamId={fieldTypeId}' was not found.");
  }
}
