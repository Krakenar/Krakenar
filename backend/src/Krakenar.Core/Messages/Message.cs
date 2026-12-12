using Krakenar.Contracts.Messages;
using Krakenar.Core.Actors;
using Krakenar.Core.Messages.Events;
using Krakenar.Core.Realms;
using Krakenar.Core.Senders;
using Krakenar.Core.Templates;

namespace Krakenar.Core.Messages;

public sealed class Message : AggregateRoot, IEntityProvider
{
  public const string EntityType = "Message";

  public new MessageId Id => new(base.Id);
  public RealmId? RealmId => Id.RealmId;
  public Guid EntityId => Id.EntityId;

  public bool IgnoreUserLocale { get; private set; }

  public bool IsDemo { get; private set; }

  public MessageStatus Status { get; private set; }

  public Message(
    MessageId messageId,
    // TODO(fpion): Subject; 🔒encrypted
    // TODO(fpion): Body; 🔒encrypted
    // TODO(fpion): Recipients
    Sender sender,
    Template template,
    bool ignoreUserLocale = false,
    // TODO(fpion): locales; User? Target? Fallback? Default?
    // TODO(fpion): variables; 🔒encrypted
    bool isDemo = false,
    DateTime? createdOn = null,
    ActingParty? party = null) : base(messageId.StreamId)
  {
    RealmMismatchException.ThrowIfMismatch(this, sender);
    RealmMismatchException.ThrowIfMismatch(this, template);

    Raise(new MessageCreated(ignoreUserLocale, isDemo), createdOn, party);
  }
  private void Handle(MessageCreated @event)
  {
    IgnoreUserLocale = @event.IgnoreUserLocale;

    IsDemo = @event.IsDemo;

    Status = MessageStatus.Unsent;
  }

  public void Delete(DateTime? deletedOn = null, ActingParty? party = null)
  {
    if (!IsDeleted)
    {
      Raise(new MessageDeleted(), deletedOn, party);
    }
  }

  public EntityKey GetEntityKey() => new(EntityType, EntityId, RealmId);
}
