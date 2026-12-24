using Krakenar.Contracts.Senders;
using Krakenar.Core;
using Krakenar.Core.Senders;
using Krakenar.EntityFrameworkCore.Projectors;
using Krakenar.EntityFrameworkCore.Queriers;
using Krakenar.Infrastructure.Events;
using Microsoft.EntityFrameworkCore;

namespace Krakenar.EntityFrameworkCore.Repositories;

internal sealed class SenderRepository : Repository, ISenderRepository
{
  private readonly IApplicationContext _applicationContext;
  private readonly KrakenarContext _database;
  private readonly IEnumerable<IProjector<SenderId>> _projectors;

  public SenderRepository(
    IApplicationContext applicationContext,
    KrakenarContext database,
    IEventStore eventStore,
    IEnumerable<IProjector<SenderId>> projectors) : base(eventStore)
  {
    _applicationContext = applicationContext;
    _database = database;
    _projectors = projectors;
  }

  public async Task<Sender?> LoadAsync(SenderId id, CancellationToken cancellationToken)
  {
    return await LoadAsync<Sender>(id.StreamId, cancellationToken);
  }
  public async Task<IReadOnlyCollection<Sender>> LoadAsync(IEnumerable<SenderId> ids, CancellationToken cancellationToken)
  {
    return await LoadAsync<Sender>(ids.Select(id => id.StreamId), cancellationToken);
  }
  public async Task<Sender?> LoadDefaultAsync(SenderKind kind, CancellationToken cancellationToken)
  {
    string? streamId = await _database.Senders
      .WhereRealm(_applicationContext.RealmId)
      .Where(x => x.Kind == kind && x.IsDefault)
      .Select(x => x.StreamId)
      .SingleOrDefaultAsync(cancellationToken);
    return streamId is null ? null : await LoadAsync(new SenderId(streamId), cancellationToken);
  }

  public async Task SaveAsync(Sender sender, CancellationToken cancellationToken)
  {
    await SaveAsync([sender], cancellationToken);
  }
  public async Task SaveAsync(IEnumerable<Sender> senders, CancellationToken cancellationToken)
  {
    foreach (Sender sender in senders)
    {
      if (sender.HasChanges)
      {
        EventStore.Append(sender.StreamId, sender.Changes);

        foreach (IProjector<SenderId> projector in _projectors)
        {
          await projector.ProjectAsync(sender.Id, sender.Changes, cancellationToken);
        }
      }
    }

    await _database.SaveChangesAsync(cancellationToken);

    foreach (Sender sender in senders)
    {
      sender.ClearChanges();
    }
  }
}
