using Krakenar.Core.Messages;
using Krakenar.Core.Messages.Events;

namespace Krakenar.EntityFrameworkCore.Entities;

internal sealed class MessageEntity : AggregateEntity, IRealmScopedEntity
{
  public int MessageId { get; private set; }

  public RealmEntity? Realm { get; private set; }
  public int? RealmId { get; private set; }
  public Guid Id { get; private set; }

  public MessageEntity(MessageId messageId, int? realmId, MessageCreated e) : base(messageId.StreamId, e)
  {
    RealmId = realmId;
    Id = messageId.EntityId;
  }

  private MessageEntity()
  {
  }

  public void Apply(MessageCancelled e)
  {
    base.Apply(e);
  }

  public void Apply(MessageFailed e)
  {
    base.Apply(e);
  }
  public void Apply(MessageSucceeded e)
  {
    base.Apply(e);
  }
}
