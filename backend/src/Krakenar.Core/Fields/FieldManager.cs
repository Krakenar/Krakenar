using Krakenar.Core.Fields.Events;

namespace Krakenar.Core.Fields;

public interface IFieldManager
{
  Task<FieldType> FindAsync(string idOrUniqueName, string propertyName, CancellationToken cancellationToken = default);
  Task SaveAsync(FieldType fieldType, CancellationToken cancellationToken = default);
}

public class FieldManager : IFieldManager
{
  protected virtual IApplicationContext ApplicationContext { get; }
  protected virtual IFieldTypeQuerier FieldTypeQuerier { get; }
  protected virtual IFieldTypeRepository FieldTypeRepository { get; }

  public FieldManager(IApplicationContext applicationContext, IFieldTypeQuerier fieldTypeQuerier, IFieldTypeRepository fieldTypeRepository)
  {
    ApplicationContext = applicationContext;
    FieldTypeQuerier = fieldTypeQuerier;
    FieldTypeRepository = fieldTypeRepository;
  }

  public virtual async Task<FieldType> FindAsync(string idOrUniqueName, string propertyName, CancellationToken cancellationToken = default)
  {
    if (Guid.TryParse(idOrUniqueName, out Guid entityId))
    {
      FieldTypeId fieldTypeId = new(ApplicationContext.RealmId, entityId);
      FieldType? fieldType = await FieldTypeRepository.LoadAsync(fieldTypeId, cancellationToken);
      if (fieldType is not null)
      {
        return fieldType;
      }
    }

    return await FieldTypeRepository.LoadAsync(idOrUniqueName, cancellationToken)
      ?? throw new EntityNotFoundException(ApplicationContext.RealmId, FieldType.EntityType, idOrUniqueName, propertyName);
  }

  public virtual async Task SaveAsync(FieldType fieldType, CancellationToken cancellationToken)
  {
    if (fieldType.Changes.Any(change => change is FieldTypeCreated || change is FieldTypeUniqueNameChanged))
    {
      FieldTypeId? conflictId = await FieldTypeQuerier.FindIdAsync(fieldType.UniqueName.Value, cancellationToken);
      if (conflictId is not null && !Equals(conflictId, fieldType.Id))
      {
        throw new UniqueNameAlreadyUsedException(fieldType, conflictId);
      }
    }

    await FieldTypeRepository.SaveAsync(fieldType, cancellationToken);
  }
}
