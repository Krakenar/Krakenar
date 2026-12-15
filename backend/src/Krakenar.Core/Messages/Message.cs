using Krakenar.Contracts.Messages;
using Krakenar.Contracts.Senders;
using Krakenar.Core.Actors;
using Krakenar.Core.Localization;
using Krakenar.Core.Messages.Events;
using Krakenar.Core.Realms;
using Krakenar.Core.Senders;
using Krakenar.Core.Templates;
using MediaTypeNames = System.Net.Mime.MediaTypeNames;

namespace Krakenar.Core.Messages;

public sealed class Message : AggregateRoot, IEntityProvider
{
  public const string EntityType = "Message";

  public new MessageId Id => new(base.Id);
  public StreamId StreamId => Id.StreamId;
  public RealmId? RealmId => Id.RealmId;
  public Guid EntityId => Id.EntityId;

  private SenderSummary? _sender = null;
  public SenderSummary Sender => _sender ?? throw new InvalidOperationException("The message has not been initialized.");
  private readonly List<Recipient> _recipients = [];
  public IReadOnlyCollection<Recipient> Recipients => _recipients.AsReadOnly();

  private TemplateSummary? _template = null;
  public TemplateSummary Template => _template ?? throw new InvalidOperationException("The message has not been initialized.");

  public bool IgnoreUserLocale { get; private set; }
  public Locale? RequestedLocale { get; private set; }
  private Locale? _resolvedLocale = null;
  public Locale ResolvedLocale => _resolvedLocale ?? throw new InvalidOperationException("The message has not been initialized.");

  private readonly Dictionary<Identifier, VariableValue> _variables = [];
  public IReadOnlyDictionary<Identifier, VariableValue> Variables => _variables.AsReadOnly();

  public TemplateSubject? Subject { get; private set; }
  private TemplateContent? _body = null;
  public TemplateContent Body => _body ?? throw new InvalidOperationException("The message has not been initialized.");

  public bool IsDemo { get; private set; }
  public bool IsDryRun { get; private set; }

  public DateTime ScheduledOn { get; private set; }
  public MessageStatus Status { get; private set; }

  public Message() : base()
  {
  }

  public Message(
    MessageId messageId,
    Sender sender,
    IReadOnlyCollection<Recipient> recipients,
    Template template,
    Locale resolvedLocale,
    TemplateContent body,
    bool ignoreUserLocale = false,
    Locale? requestedLocale = null,
    IReadOnlyDictionary<Identifier, VariableValue>? variables = null,
    TemplateSubject? subject = null,
    bool isDemo = false,
    bool isDryRun = false,
    DateTime? scheduledOn = null,
    DateTime? createdOn = null,
    ActingParty? party = null) : base(messageId.StreamId)
  {
    RealmMismatchException.ThrowIfMismatch(this, sender);

    int to = 0;
    foreach (Recipient recipient in recipients)
    {
      if (recipient.Type == RecipientType.To)
      {
        to++;
      }

      if (recipient.User is not null)
      {
        RealmMismatchException.ThrowIfMismatch(this, recipient.User, nameof(recipients));
      }

      switch (sender.Kind)
      {
        case SenderKind.Email:
          if (recipient.Email is null)
          {
            throw new MissingRecipientContactException(SenderKind.Email);
          }
          break;
        case SenderKind.Phone:
          if (recipient.Phone is null)
          {
            throw new MissingRecipientContactException(SenderKind.Phone);
          }
          break;
        default:
          throw new SenderKindNotSupportedException(sender.Kind);
      }
    }
    if (to == 0)
    {
      throw new MissingToRecipientException(nameof(Recipients));
    }

    RealmMismatchException.ThrowIfMismatch(this, template);
    if (!AreCompatible(sender.Kind, body.Type))
    {
      throw new IncompatibleSenderKindException(sender.Kind, body.Type);
    }

    MessageCreated @event = new(
      SenderSummary.Create(sender),
      recipients,
      TemplateSummary.Create(template),
      ignoreUserLocale,
      requestedLocale,
      resolvedLocale,
      variables,
      subject,
      body,
      isDemo,
      isDryRun,
      scheduledOn ?? DateTime.Now);
    Raise(@event, createdOn, party);
  }
  private void Handle(MessageCreated @event)
  {
    _sender = @event.Sender;
    _recipients.Clear();
    _recipients.AddRange(@event.Recipients);

    _template = @event.Template;

    IgnoreUserLocale = @event.IgnoreUserLocale;
    RequestedLocale = @event.RequestedLocale;
    _resolvedLocale = @event.ResolvedLocale;

    if (@event.Variables is not null)
    {
      _variables.Clear();
      foreach (KeyValuePair<Identifier, VariableValue> variable in @event.Variables)
      {
        _variables[variable.Key] = variable.Value;
      }
    }

    Subject = @event.MessageSubject;
    _body = @event.Body;

    IsDemo = @event.IsDemo;
    IsDryRun = @event.IsDryRun;

    Status = MessageStatus.Pending;
    ScheduledOn = @event.ScheduledOn;
  }

  public static bool AreCompatible(SenderKind senderKind, string contentType)
  {
    switch (senderKind)
    {
      case SenderKind.Email:
        return contentType == MediaTypeNames.Text.Plain || contentType == MediaTypeNames.Text.Html;
      case SenderKind.Phone:
        return contentType == MediaTypeNames.Text.Html;
      default:
        throw new SenderKindNotSupportedException(senderKind);
    }
  }

  public void Cancel(DateTime? cancelledOn = null, ActingParty? party = null)
  {
    switch (Status)
    {
      case MessageStatus.Cancelled:
        break;
      case MessageStatus.Pending:
        Raise(new MessageCancelled(), cancelledOn, party);
        break;
      default:
        throw new MessageCannotBeCancelledException(this);
    }
  }
  private void Handle(MessageCancelled _)
  {
    Status = MessageStatus.Cancelled;
  }

  public void Delete(DateTime? deletedOn = null, ActingParty? party = null)
  {
    if (!IsDeleted)
    {
      Raise(new MessageDeleted(), deletedOn, party);
    }
  }

  public void Fail(DateTime? failedOn = null, ActingParty? party = null)
  {
    Raise(new MessageFailed(), failedOn, party);
  }
  private void Handle(MessageFailed _)
  {
    Status = MessageStatus.Failed;
  }

  public EntityKey GetEntityKey() => new(EntityType, EntityId, RealmId);

  public void Succeed(DateTime? succeededOn = null, ActingParty? party = null)
  {
    Raise(new MessageSucceeded(), succeededOn, party);
  }
  private void Handle(MessageSucceeded _)
  {
    Status = MessageStatus.Succeeded;
  }

  public override string ToString() => Subject is null ? base.ToString() : $"{Subject} | {base.ToString()}";
}
