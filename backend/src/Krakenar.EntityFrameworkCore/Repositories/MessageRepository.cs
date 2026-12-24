using Krakenar.Core.Messages;
using Krakenar.EntityFrameworkCore.Projectors;
using Krakenar.Infrastructure.Events;

namespace Krakenar.EntityFrameworkCore.Repositories;

internal sealed class MessageRepository : Repository, IMessageRepository
{
  private readonly KrakenarContext _database;
  private readonly IEnumerable<IProjector<MessageId>> _projectors;

  public MessageRepository(
    KrakenarContext database,
    IEventStore eventStore,
    IEnumerable<IProjector<MessageId>> projectors) : base(eventStore)
  {
    _database = database;
    _projectors = projectors;
  }

  public async Task<Message?> LoadAsync(MessageId id, CancellationToken cancellationToken)
  {
    return await LoadAsync<Message>(id.StreamId, cancellationToken);
  }
  public async Task<IReadOnlyCollection<Message>> LoadAsync(IEnumerable<MessageId> ids, CancellationToken cancellationToken)
  {
    return await LoadAsync<Message>(ids.Select(id => id.StreamId), cancellationToken);
  }

  public async Task SaveAsync(Message message, CancellationToken cancellationToken)
  {
    await SaveAsync([message], cancellationToken);
  }
  public async Task SaveAsync(IEnumerable<Message> messages, CancellationToken cancellationToken)
  {
    foreach (Message message in messages)
    {
      if (message.HasChanges)
      {
        EventStore.Append(message.StreamId, message.Changes);

        foreach (IProjector<MessageId> projector in _projectors)
        {
          await projector.ProjectAsync(message.Id, message.Changes, cancellationToken);
        }
      }
    }

    await _database.SaveChangesAsync(cancellationToken);

    foreach (Message message in messages)
    {
      message.ClearChanges();
    }
  }
}
