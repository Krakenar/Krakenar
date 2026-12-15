using Krakenar.Core.Passwords;
using Krakenar.Core.Users;
using Krakenar.EntityFrameworkCore.Entities;
using Krakenar.EntityFrameworkCore.Projectors;
using Krakenar.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace Krakenar.EntityFrameworkCore.Repositories;

internal sealed class OneTimePasswordRepository : Repository, IOneTimePasswordRepository
{
  private readonly KrakenarContext _database;
  private readonly IEnumerable<IProjector<OneTimePasswordId>> _projectors;

  public OneTimePasswordRepository(
    KrakenarContext database,
    IEventStore eventStore,
    IEnumerable<IProjector<OneTimePasswordId>> projectors) : base(eventStore)
  {
    _database = database;
    _projectors = projectors;
  }

  public async Task<OneTimePassword?> LoadAsync(OneTimePasswordId id, CancellationToken cancellationToken)
  {
    return await LoadAsync<OneTimePassword>(id.StreamId, cancellationToken);
  }
  public async Task<IReadOnlyCollection<OneTimePassword>> LoadAsync(IEnumerable<OneTimePasswordId> ids, CancellationToken cancellationToken)
  {
    return await LoadAsync<OneTimePassword>(ids.Select(id => id.StreamId), cancellationToken);
  }
  public async Task<IReadOnlyCollection<OneTimePassword>> LoadAsync(UserId userId, CancellationToken cancellationToken)
  {
    string[] streamIds = await _database.OneTimePasswords
      .Where(x => x.User!.StreamId == userId.Value)
      .Select(x => x.StreamId)
      .ToArrayAsync(cancellationToken);
    return await LoadAsync(streamIds.Select(streamId => new OneTimePasswordId(streamId)), cancellationToken);
  }

  public async Task SaveAsync(OneTimePassword oneTimePassword, CancellationToken cancellationToken)
  {
    await SaveAsync([oneTimePassword], cancellationToken);
  }
  public async Task SaveAsync(IEnumerable<OneTimePassword> oneTimePasswords, CancellationToken cancellationToken)
  {
    foreach (OneTimePassword oneTimePassword in oneTimePasswords)
    {
      if (oneTimePassword.HasChanges)
      {
        EventStore.Append(oneTimePassword.StreamId, oneTimePassword.Changes);

        foreach (IProjector<OneTimePasswordId> projector in _projectors)
        {
          await projector.ProjectAsync(oneTimePassword.Id, oneTimePassword.Changes, cancellationToken);
        }
      }
    }

    await _database.SaveChangesAsync(cancellationToken);

    foreach (OneTimePassword oneTimePassword in oneTimePasswords)
    {
      oneTimePassword.ClearChanges();
    }
  }
}
