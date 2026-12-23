using Krakenar.Core;
using Krakenar.Core.Messages;
using Krakenar.Core.Messages.Events;
using Krakenar.Core.Users;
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

        SenderEntity sender = await _database.Senders.SingleOrDefaultAsync(x => x.StreamId == created.Sender.Id.Value, cancellationToken)
          ?? throw new InvalidOperationException($"The sender entity 'StreamId={created.Sender.Id}' was not found.");
        TemplateEntity template = await _database.Templates.SingleOrDefaultAsync(x => x.StreamId == created.Template.Id.Value, cancellationToken)
          ?? throw new InvalidOperationException($"The template entity 'StreamId={created.Template.Id}' was not found.");

        IReadOnlyDictionary<UserId, int> userIds = await FindUsersAsync(created.Recipients, cancellationToken);

        message = new MessageEntity(messageId, _applicationContext.RealmRowId, sender, template, userIds, created);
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
          case MessageProcessing processing:
            message.Apply(processing);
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

  private async Task<IReadOnlyDictionary<UserId, int>> FindUsersAsync(IEnumerable<Recipient> recipients, CancellationToken cancellationToken)
  {
    HashSet<string> streamIds = new(capacity: recipients.Count());
    foreach (Recipient recipient in recipients)
    {
      if (recipient.UserId is not null)
      {
        streamIds.Add(recipient.UserId.Value);
      }
    }

    if (streamIds.Count < 1)
    {
      return new Dictionary<UserId, int>();
    }

    return await _database.Users
      .Where(x => streamIds.Contains(x.StreamId))
      .Select(x => new { x.StreamId, x.UserId })
      .ToDictionaryAsync(x => new UserId(x.StreamId), x => x.UserId, cancellationToken);
  }
}
