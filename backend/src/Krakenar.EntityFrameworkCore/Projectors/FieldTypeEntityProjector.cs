using Krakenar.Core;
using Krakenar.Core.Fields;
using Krakenar.Core.Fields.Events;
using Krakenar.EntityFrameworkCore.Entities;
using Microsoft.EntityFrameworkCore;

namespace Krakenar.EntityFrameworkCore.Projectors;

internal sealed class FieldTypeEntityProjector : IProjector<FieldTypeId>
{
  private readonly IApplicationContext _applicationContext;
  private readonly KrakenarContext _database;

  public FieldTypeEntityProjector(IApplicationContext applicationContext, KrakenarContext database)
  {
    _applicationContext = applicationContext;
    _database = database;
  }

  public async Task ProjectAsync(FieldTypeId fieldTypeId, IEnumerable<DomainEvent> changes, CancellationToken cancellationToken)
  {
    FieldTypeEntity? fieldType = await _database.FieldTypes.SingleOrDefaultAsync(x => x.StreamId == fieldTypeId.Value, cancellationToken);
    foreach (DomainEvent change in changes.OrderBy(change => change.Version))
    {
      long expectedVersion = change.Version - 1;

      if (change is FieldTypeCreated created)
      {
        if (fieldType is not null)
        {
          throw new InvalidStreamVersionException(fieldType, expectedVersion);
        }

        fieldType = new FieldTypeEntity(fieldTypeId, _applicationContext.RealmRowId, created);
        _database.FieldTypes.Add(fieldType);
      }
      else if (fieldType is null)
      {
        throw new InvalidStreamVersionException(fieldTypeId.Value, expectedVersion);
      }
      else if (fieldType.Version != expectedVersion)
      {
        throw new InvalidStreamVersionException(fieldType, expectedVersion);
      }
      else
      {
        switch (change)
        {
          case FieldTypeBooleanSettingsChanged booleanSettingsChanged:
            fieldType.Apply(booleanSettingsChanged);
            break;
          case FieldTypeDateTimeSettingsChanged dateTimeSettingsChanged:
            fieldType.Apply(dateTimeSettingsChanged);
            break;
          case FieldTypeDeleted:
            _database.FieldTypes.Remove(fieldType);
            break;
          case FieldTypeNumberSettingsChanged numberSettingsChanged:
            fieldType.Apply(numberSettingsChanged);
            break;
          case FieldTypeRelatedContentSettingsChanged relatedContentSettingsChanged:
            fieldType.Apply(relatedContentSettingsChanged);
            break;
          case FieldTypeRichTextSettingsChanged richTextSettingsChanged:
            fieldType.Apply(richTextSettingsChanged);
            break;
          case FieldTypeSelectSettingsChanged selectSettingsChanged:
            fieldType.Apply(selectSettingsChanged);
            break;
          case FieldTypeStringSettingsChanged stringSettingsChanged:
            fieldType.Apply(stringSettingsChanged);
            break;
          case FieldTypeTagsSettingsChanged tagsSettingsChanged:
            fieldType.Apply(tagsSettingsChanged);
            break;
          case FieldTypeUniqueNameChanged uniqueNameChanged:
            fieldType.Apply(uniqueNameChanged);
            break;
          case FieldTypeUpdated updated:
            fieldType.Apply(updated);
            break;
          default:
            throw new EventNotSupportedException<FieldTypeEntity>(change);
        }

      }
    }
  }
}
