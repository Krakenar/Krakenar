using Krakenar.Contracts.Messages;
using Krakenar.Core.Messages;
using Krakenar.Core.Messages.Events;
using Logitar;

namespace Krakenar.EntityFrameworkCore.Entities;

internal sealed class MessageEntity : AggregateEntity, IRealmScopedEntity
{
  public int MessageId { get; private set; }

  public RealmEntity? Realm { get; private set; }
  public int? RealmId { get; private set; }
  public Guid Id { get; private set; }

  // TODO(fpion): Sender

  // TODO(fpion): Template

  public bool IgnoreUserLocale { get; private set; }
  public string? RequestedLocale { get; private set; }
  public string ResolvedLocale { get; private set; } = string.Empty;

  public string? Variables { get; private set; }

  public string? Subject { get; private set; }
  public string BodyType { get; private set; } = string.Empty;
  public string BodyText { get; private set; } = string.Empty;

  public bool IsDemo { get; private set; }
  public bool IsDryRun { get; private set; }

  public DateTime ScheduledOn { get; private set; }
  public MessageStatus Status { get; private set; }

  // TODO(fpion): Recipients

  public MessageEntity(MessageId messageId, int? realmId, MessageCreated @event) : base(messageId.StreamId, @event)
  {
    RealmId = realmId;
    Id = messageId.EntityId;

    IgnoreUserLocale = @event.IgnoreUserLocale;
    RequestedLocale = @event.RequestedLocale?.Code;
    ResolvedLocale = @event.ResolvedLocale.Code;

    if (@event.Variables is not null && @event.Variables.Count > 0)
    {
      Variables = JsonSerializer.Serialize(@event.Variables.ToDictionary(x => x.Key.Value, x => x.Value.Value));
    }

    Subject = @event.Subject?.Value;
    BodyType = @event.Body.Type;
    BodyText = @event.Body.Text;

    IsDemo = @event.IsDemo;
    IsDryRun = @event.IsDryRun;

    ScheduledOn = @event.ScheduledOn.AsUniversalTime();
    Status = MessageStatus.Pending;
  }

  private MessageEntity()
  {
  }

  public void Apply(MessageCancelled @event)
  {
    base.Apply(@event);

    Status = MessageStatus.Cancelled;
  }

  public void Apply(MessageFailed @event)
  {
    base.Apply(@event);

    Status = MessageStatus.Failed;
  }
  public void Apply(MessageSucceeded @event)
  {
    base.Apply(@event);

    Status = MessageStatus.Succeeded;
  }
}
