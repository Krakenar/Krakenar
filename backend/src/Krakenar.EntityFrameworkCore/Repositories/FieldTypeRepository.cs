using Krakenar.Core;
using Krakenar.Core.Fields;
using Krakenar.EntityFrameworkCore.Projectors;
using Krakenar.EntityFrameworkCore.Queriers;
using Krakenar.Infrastructure.Events;
using Microsoft.EntityFrameworkCore;

namespace Krakenar.EntityFrameworkCore.Repositories;

internal sealed class FieldTypeRepository : Repository, IFieldTypeRepository
{
  private readonly IApplicationContext _applicationContext;
  private readonly KrakenarContext _database;
  private readonly IEnumerable<IProjector<FieldTypeId>> _projectors;

  public FieldTypeRepository(
    IApplicationContext applicationContext,
    KrakenarContext database,
    IEventStore eventStore,
    IEnumerable<IProjector<FieldTypeId>> projectors) : base(eventStore)
  {
    _applicationContext = applicationContext;
    _database = database;
    _projectors = projectors;
  }

  public async Task<FieldType?> LoadAsync(FieldTypeId id, CancellationToken cancellationToken)
  {
    return await LoadAsync<FieldType>(id.StreamId, cancellationToken);
  }
  public async Task<FieldType?> LoadAsync(string uniqueName, CancellationToken cancellationToken)
  {
    string? streamId = await _database.FieldTypes
      .WhereRealm(_applicationContext.RealmId)
      .Where(x => x.UniqueNameNormalized == UniqueName.Normalize(uniqueName))
      .Select(x => x.StreamId)
      .SingleOrDefaultAsync(cancellationToken);
    return streamId is null ? null : await LoadAsync(new FieldTypeId(streamId), cancellationToken);
  }
  public async Task<IReadOnlyCollection<FieldType>> LoadAsync(IEnumerable<FieldTypeId> ids, CancellationToken cancellationToken)
  {
    return await LoadAsync<FieldType>(ids.Select(id => id.StreamId), cancellationToken);
  }

  public async Task SaveAsync(FieldType fieldType, CancellationToken cancellationToken)
  {
    await SaveAsync([fieldType], cancellationToken);
  }
  public async Task SaveAsync(IEnumerable<FieldType> fieldTypes, CancellationToken cancellationToken)
  {
    foreach (FieldType fieldType in fieldTypes)
    {
      if (fieldType.HasChanges)
      {
        EventStore.Append(fieldType.StreamId, fieldType.Changes);

        foreach (IProjector<FieldTypeId> projector in _projectors)
        {
          await projector.ProjectAsync(fieldType.Id, fieldType.Changes, cancellationToken);
        }
      }
    }

    await _database.SaveChangesAsync(cancellationToken);

    foreach (FieldType fieldType in fieldTypes)
    {
      fieldType.ClearChanges();
    }
  }
}
