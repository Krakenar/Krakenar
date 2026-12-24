using Krakenar.Core;
using Krakenar.Core.Contents;
using Krakenar.EntityFrameworkCore.Projectors;
using Krakenar.EntityFrameworkCore.Queriers;
using Krakenar.Infrastructure.Events;
using Microsoft.EntityFrameworkCore;

namespace Krakenar.EntityFrameworkCore.Repositories;

internal sealed class ContentTypeRepository : Repository, IContentTypeRepository
{
  private readonly IApplicationContext _applicationContext;
  private readonly KrakenarContext _database;
  private readonly IEnumerable<IProjector<ContentTypeId>> _projectors;

  public ContentTypeRepository(
    IApplicationContext applicationContext,
    KrakenarContext database,
    IEventStore eventStore,
    IEnumerable<IProjector<ContentTypeId>> projectors) : base(eventStore)
  {
    _applicationContext = applicationContext;
    _database = database;
    _projectors = projectors;
  }

  public async Task<ContentType?> LoadAsync(ContentTypeId id, CancellationToken cancellationToken)
  {
    return await LoadAsync<ContentType>(id.StreamId, cancellationToken);
  }
  public async Task<ContentType?> LoadAsync(string uniqueName, CancellationToken cancellationToken)
  {
    string? streamId = await _database.ContentTypes
      .WhereRealm(_applicationContext.RealmId)
      .Where(x => x.UniqueNameNormalized == UniqueName.Normalize(uniqueName))
      .Select(x => x.StreamId)
      .SingleOrDefaultAsync(cancellationToken);
    return streamId is null ? null : await LoadAsync(new ContentTypeId(streamId), cancellationToken);
  }
  public async Task<IReadOnlyCollection<ContentType>> LoadAsync(IEnumerable<ContentTypeId> ids, CancellationToken cancellationToken)
  {
    return await LoadAsync<ContentType>(ids.Select(id => id.StreamId), cancellationToken);
  }

  public async Task SaveAsync(ContentType contentType, CancellationToken cancellationToken)
  {
    await SaveAsync([contentType], cancellationToken);
  }
  public async Task SaveAsync(IEnumerable<ContentType> contentTypes, CancellationToken cancellationToken)
  {
    foreach (ContentType contentType in contentTypes)
    {
      if (contentType.HasChanges)
      {
        EventStore.Append(contentType.StreamId, contentType.Changes);

        foreach (IProjector<ContentTypeId> projector in _projectors)
        {
          await projector.ProjectAsync(contentType.Id, contentType.Changes, cancellationToken);
        }
      }
    }

    await _database.SaveChangesAsync(cancellationToken);

    foreach (ContentType contentType in contentTypes)
    {
      contentType.ClearChanges();
    }
  }
}
