using Krakenar.Contracts.Messages;
using Krakenar.Contracts.Senders;
using Krakenar.Core.Actors;
using Krakenar.Core.Messages;
using Krakenar.Core.Messages.Events;
using Krakenar.Core.Users;
using Logitar;

namespace Krakenar.EntityFrameworkCore.Entities;

internal sealed class MessageEntity : AggregateEntity, IRealmScopedEntity
{
  public int MessageId { get; private set; }

  public RealmEntity? Realm { get; private set; }
  public int? RealmId { get; private set; }
  public Guid Id { get; private set; }

  public SenderEntity? Sender { get; private set; }
  public int? SenderId { get; private set; }
  public bool SenderIsDefault { get; private set; }
  public string? SenderEmailAddress { get; private set; }
  public string? SenderPhoneCountryCode { get; private set; }
  public string? SenderPhoneNumber { get; private set; }
  public string? SenderPhoneExtension { get; private set; }
  public string? SenderPhoneE164Formatted { get; private set; }
  public string? SenderDisplayName { get; private set; }
  public SenderProvider SenderProvider { get; private set; }

  public int RecipientCount { get; private set; }
  public List<RecipientEntity> Recipients { get; private set; } = [];

  public TemplateEntity? Template { get; private set; }
  public int? TemplateId { get; private set; }
  public string TemplateUniqueName { get; private set; } = string.Empty;
  public string? TemplateDisplayName { get; private set; }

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

  public MessageEntity(
    MessageId messageId,
    int? realmId,
    SenderEntity sender,
    TemplateEntity template,
    IReadOnlyDictionary<UserId, int> userIds,
    MessageCreated @event) : base(messageId.StreamId, @event)
  {
    RealmId = realmId;
    Id = messageId.EntityId;

    Sender = sender;
    SenderId = sender.SenderId;
    SenderIsDefault = sender.IsDefault;
    SenderEmailAddress = sender.EmailAddress;
    SenderPhoneCountryCode = sender.PhoneCountryCode;
    SenderPhoneNumber = sender.PhoneNumber;
    SenderPhoneExtension = sender.PhoneExtension;
    SenderPhoneE164Formatted = sender.PhoneE164Formatted;
    SenderDisplayName = sender.DisplayName;
    SenderProvider = sender.Provider;

    foreach (Recipient recipient in @event.Recipients)
    {
      int? userId = recipient.UserId is null ? null : userIds[recipient.UserId];
      Recipients.Add(new RecipientEntity(recipient, userId));
    }
    RecipientCount = Recipients.Count;

    Template = template;
    TemplateId = template.TemplateId;
    TemplateUniqueName = template.UniqueName;
    TemplateDisplayName = template.DisplayName;

    IgnoreUserLocale = @event.IgnoreUserLocale;
    RequestedLocale = @event.RequestedLocale?.Code;
    ResolvedLocale = @event.ResolvedLocale.Code;

    if (@event.Variables is not null && @event.Variables.Count > 0)
    {
      Variables = JsonSerializer.Serialize(@event.Variables.ToDictionary(x => x.Key.Value, x => x.Value.Value));
    }

    Subject = @event.MessageSubject?.Value;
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

  public override IReadOnlyCollection<ActorId> GetActorIds()
  {
    HashSet<ActorId> actorIds = new(base.GetActorIds());
    if (Realm is not null)
    {
      actorIds.AddRange(Realm.GetActorIds());
    }
    if (Sender is not null)
    {
      actorIds.AddRange(Sender.GetActorIds());
    }
    foreach (RecipientEntity recipient in Recipients)
    {
      if (recipient.User is not null)
      {
        actorIds.AddRange(recipient.User.GetActorIds());
      }
    }
    if (Template is not null)
    {
      actorIds.AddRange(Template.GetActorIds());
    }
    return actorIds;
  }

  public override string ToString() => Subject is null ? base.ToString() : $"{Subject} | {base.ToString()}";
}
