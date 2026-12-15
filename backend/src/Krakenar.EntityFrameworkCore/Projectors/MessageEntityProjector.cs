using Krakenar.Core;
using Krakenar.Core.Messages;
using Krakenar.Core.Messages.Events;
using Krakenar.EntityFrameworkCore.Entities;
using Microsoft.EntityFrameworkCore;

namespace Krakenar.EntityFrameworkCore.Projectors;

internal sealed class MessageEntityProjector : IProjector<MessageId>
{
  private readonly IApplicationContext _applicationContext;
  private readonly KrakenarContext _database;

  public MessageEntityProjector(IApplicationContext applicationContext, KrakenarContext database)
  {
    _applicationContext = applicationContext;
    _database = database;
  }

  public async Task ProjectAsync(MessageId messageId, IEnumerable<DomainEvent> changes, CancellationToken cancellationToken)
  {
    MessageEntity? message = await _database.Messages.SingleOrDefaultAsync(x => x.StreamId == messageId.Value, cancellationToken);
    foreach (DomainEvent change in changes.OrderBy(change => change.Version))
    {
      long expectedVersion = change.Version - 1;

      if (change is MessageCreated created)
      {
        if (message is not null)
        {
          throw new InvalidStreamVersionException(message, expectedVersion);
        }

        message = new MessageEntity(messageId, _applicationContext.RealmRowId, created);
        _database.Messages.Add(message);
      }
      else if (message is null)
      {
        throw new InvalidStreamVersionException(messageId.Value, expectedVersion);
      }
      else if (message.Version != expectedVersion)
      {
        throw new InvalidStreamVersionException(message, expectedVersion);
      }
      else
      {
        switch (change)
        {
          case MessageDeleted:
            _database.Messages.Remove(message);
            break;
          case MessageCancelled cancelled:
            message.Apply(cancelled);
            break;
          case MessageFailed failed:
            message.Apply(failed);
            break;
          case MessageSucceeded succeeded:
            message.Apply(succeeded);
            break;
          default:
            throw new EventNotSupportedException<MessageEntity>(change);
        }
      }
    }
  }
}
