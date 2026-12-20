using Krakenar.Core;
using Krakenar.Core.Contents;
using Krakenar.EntityFrameworkCore.Projectors;
using Krakenar.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace Krakenar.EntityFrameworkCore.Repositories;

internal sealed class ContentRepository : Repository, IContentRepository
{
  private readonly KrakenarContext _database;
  private readonly IEnumerable<IProjector<ContentId>> _projectors;

  public ContentRepository(
    KrakenarContext database,
    IEventStore eventStore,
    IEnumerable<IProjector<ContentId>> projectors) : base(eventStore)
  {
    _database = database;
    _projectors = projectors;
  }

  public async Task<Content?> LoadAsync(ContentId id, CancellationToken cancellationToken)
  {
    return await LoadAsync<Content>(id.StreamId, cancellationToken);
  }
  public async Task<IReadOnlyCollection<Content>> LoadAsync(IEnumerable<ContentId> ids, CancellationToken cancellationToken)
  {
    return await LoadAsync<Content>(ids.Select(id => id.StreamId), cancellationToken);
  }

  public async Task SaveAsync(Content content, CancellationToken cancellationToken)
  {
    await SaveAsync([content], cancellationToken);
  }
  public async Task SaveAsync(IEnumerable<Content> contents, CancellationToken cancellationToken)
  {
    foreach (Content content in contents)
    {
      if (content.HasChanges)
      {
        EventStore.Append(content.StreamId, content.Changes);

        foreach (IProjector<ContentId> projector in _projectors)
        {
          await projector.ProjectAsync(content.Id, content.Changes, cancellationToken);
        }
      }
    }

    await _database.SaveChangesAsync(cancellationToken);

    foreach (Content content in contents)
    {
      content.ClearChanges();
    }
  }
}
