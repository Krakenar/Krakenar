using Krakenar.Contracts.Messages;
using Krakenar.Contracts.Senders;
using Krakenar.Core.Contacts;
using Krakenar.Core.Localization;
using Krakenar.Core.Messages.Events;
using Krakenar.Core.Realms;
using Krakenar.Core.Senders;
using Krakenar.Core.Senders.Settings;
using Krakenar.Core.Settings;
using Krakenar.Core.Templates;
using MediaTypeNames = System.Net.Mime.MediaTypeNames;

namespace Krakenar.Core.Messages;

[Trait(Traits.Category, Categories.Unit)]
public class MessageTests
{
  private readonly UniqueNameSettings _uniqueNameSettings = new();
  private readonly Locale _locale = new("en");
  private readonly TemplateContent _plainBody = TemplateContent.PlainText("Hello Ada");
  private readonly TemplateContent _htmlBody = TemplateContent.Html("<p>Hello Ada</p>");

  [Fact(DisplayName = "Constructor: it should create a message and raise MessageCreated.")]
  public void Given_ValidArguments_When_Constructed_Then_MessageCreated()
  {
    MessageId id = MessageId.NewId(realmId: null);
    Sender sender = CreateEmailSender(realmId: null);
    Template template = CreateTemplate(realmId: null);
    Recipient recipient = new(RecipientType.To, new Email("ada@example.com"), displayName: new DisplayName("Ada"));
    Dictionary<Identifier, VariableValue> variables = new()
    {
      [new Identifier("first_name")] = new VariableValue("Ada")
    };
    TemplateSubject subject = new("Welcome");
    Locale requested = new("fr-CA");
    DateTime scheduledOn = new(2026, 12, 13, 9, 0, 0, DateTimeKind.Utc);
    DateTime createdOn = new(2026, 12, 12, 8, 0, 0, DateTimeKind.Utc);

    Message message = new(
      id,
      sender,
      [recipient],
      template,
      _locale,
      _plainBody,
      ignoreUserLocale: true,
      requested,
      variables,
      subject,
      isDemo: true,
      isDryRun: true,
      scheduledOn: scheduledOn,
      createdOn: createdOn);

    Assert.Equal(id, message.Id);
    Assert.Null(message.RealmId);
    Assert.Equal(id.EntityId, message.EntityId);
    Assert.Equal(sender.Id, message.Sender.Id);
    Assert.Same(recipient, Assert.Single(message.Recipients));
    Assert.Equal(template.Id, message.Template.Id);
    Assert.True(message.IgnoreUserLocale);
    Assert.Equal(requested, message.RequestedLocale);
    Assert.Equal(_locale, message.ResolvedLocale);
    Assert.Equal("Ada", message.Variables[new Identifier("first_name")].Value);
    Assert.Equal(subject, message.Subject);
    Assert.Equal(_plainBody, message.Body);
    Assert.True(message.IsDemo);
    Assert.True(message.IsDryRun);
    Assert.Equal(scheduledOn, message.ScheduledOn);
    Assert.Equal(MessageStatus.Pending, message.Status);
    Assert.False(message.IsDeleted);
    Assert.Equal(1, message.Version);
    Assert.Equal(createdOn, message.CreatedOn);
    Assert.Equal(createdOn, message.UpdatedOn);
    Assert.StartsWith("Welcome | ", message.ToString());

    MessageCreated @event = Assert.IsType<MessageCreated>(Assert.Single(message.Changes));
    Assert.Equal(sender.Id, @event.Sender.Id);
    Assert.Equal(template.Id, @event.Template.Id);
    Assert.True(@event.IgnoreUserLocale);
    Assert.True(@event.IsDemo);
    Assert.True(@event.IsDryRun);
    Assert.Equal(scheduledOn, @event.ScheduledOn);
    Assert.Equal(requested, @event.RequestedLocale);
    Assert.Equal(_locale, @event.ResolvedLocale);
    Assert.Equal(subject, @event.MessageSubject);
    Assert.Equal(_plainBody, @event.Body);

    EntityKey key = message.GetEntityKey();
    Assert.Equal(Message.EntityType, key.Type);
    Assert.Equal(id.EntityId, key.Id);
    Assert.Null(key.RealmId);
  }

  [Fact(DisplayName = "Constructor: it should throw RealmMismatchException when the sender belongs to another realm.")]
  public void Given_DifferentRealmSender_When_Constructed_Then_RealmMismatchException()
  {
    RealmId messageRealm = RealmId.NewId();
    RealmId senderRealm = RealmId.NewId();

    Assert.Throws<RealmMismatchException>(() => CreateMessage(
      MessageId.NewId(messageRealm),
      CreateEmailSender(senderRealm),
      CreateTemplate(messageRealm),
      [CreateEmailRecipient()],
      _plainBody));
  }

  [Fact(DisplayName = "Constructor: it should throw RealmMismatchException when the template belongs to another realm.")]
  public void Given_DifferentRealmTemplate_When_Constructed_Then_RealmMismatchException()
  {
    RealmId messageRealm = RealmId.NewId();
    RealmId templateRealm = RealmId.NewId();

    Assert.Throws<RealmMismatchException>(() => CreateMessage(
      MessageId.NewId(messageRealm),
      CreateEmailSender(messageRealm),
      CreateTemplate(templateRealm),
      [CreateEmailRecipient()],
      _plainBody));
  }

  [Fact(DisplayName = "Constructor: it should throw MissingRecipientContactException when an email sender has a phone-only recipient.")]
  public void Given_EmailSenderAndPhoneRecipient_When_Constructed_Then_MissingRecipientContactException()
  {
    MissingRecipientContactException exception = Assert.Throws<MissingRecipientContactException>(() => CreateMessage(
      MessageId.NewId(null),
      CreateEmailSender(null),
      CreateTemplate(null),
      [new Recipient(RecipientType.To, phone: new Phone("+15148454636", "CA"))],
      _plainBody));

    Assert.Equal(SenderKind.Email, exception.Data["SenderKind"]);
  }

  [Fact(DisplayName = "Constructor: it should throw MissingRecipientContactException when a phone sender has an email-only recipient.")]
  public void Given_PhoneSenderAndEmailRecipient_When_Constructed_Then_MissingRecipientContactException()
  {
    MissingRecipientContactException exception = Assert.Throws<MissingRecipientContactException>(() => CreateMessage(
      MessageId.NewId(null),
      CreatePhoneSender(null),
      CreateTemplate(null),
      [CreateEmailRecipient()],
      _htmlBody));

    Assert.Equal(SenderKind.Phone, exception.Data["SenderKind"]);
  }

  [Fact(DisplayName = "Constructor: it should throw MissingToRecipientException when no To recipient is provided.")]
  public void Given_OnlyCcRecipients_When_Constructed_Then_MissingToRecipientException()
  {
    MissingToRecipientException exception = Assert.Throws<MissingToRecipientException>(() => CreateMessage(
      MessageId.NewId(null),
      CreateEmailSender(null),
      CreateTemplate(null),
      [new Recipient(RecipientType.CC, new Email("ada@example.com"))],
      _plainBody));

    Assert.Equal(nameof(Message.Recipients), exception.Data["PropertyName"]);
  }

  [Fact(DisplayName = "Constructor: it should throw IncompatibleSenderKindException when content type does not match sender kind.")]
  public void Given_PhoneSenderAndPlainTextBody_When_Constructed_Then_IncompatibleSenderKindException()
  {
    IncompatibleSenderKindException exception = Assert.Throws<IncompatibleSenderKindException>(() => CreateMessage(
      MessageId.NewId(null),
      CreatePhoneSender(null),
      CreateTemplate(null),
      [new Recipient(RecipientType.To, phone: new Phone("+15148454636", "CA"))],
      _plainBody));

    Assert.Equal(SenderKind.Phone, exception.Data["SenderKind"]);
    Assert.Equal(MediaTypeNames.Text.Plain, exception.Data["ContentType"]);
  }

  [Fact(DisplayName = "AreCompatible: it should accept email with plain/html and phone with html only.")]
  public void Given_SenderKindAndContentType_When_AreCompatible_Then_Expected()
  {
    Assert.True(Message.AreCompatible(SenderKind.Email, MediaTypeNames.Text.Plain));
    Assert.True(Message.AreCompatible(SenderKind.Email, MediaTypeNames.Text.Html));
    Assert.False(Message.AreCompatible(SenderKind.Phone, MediaTypeNames.Text.Plain));
    Assert.True(Message.AreCompatible(SenderKind.Phone, MediaTypeNames.Text.Html));
    Assert.Throws<SenderKindNotSupportedException>(() => Message.AreCompatible((SenderKind)999, MediaTypeNames.Text.Plain));
  }

  [Fact(DisplayName = "Cancel: it should cancel a pending message and ignore subsequent calls.")]
  public void Given_PendingMessage_When_Cancel_Then_CancelledOnce()
  {
    Message message = CreateMessage(
      MessageId.NewId(null),
      CreateEmailSender(null),
      CreateTemplate(null),
      [CreateEmailRecipient()],
      _plainBody);
    message.ClearChanges();
    DateTime cancelledOn = new(2026, 12, 13, 10, 0, 0, DateTimeKind.Utc);

    message.Cancel(cancelledOn);
    Assert.Equal(MessageStatus.Cancelled, message.Status);
    Assert.Equal(2, message.Version);
    Assert.Equal(cancelledOn, message.UpdatedOn);
    Assert.IsType<MessageCancelled>(Assert.Single(message.Changes));

    message.ClearChanges();
    message.Cancel();
    Assert.Equal(MessageStatus.Cancelled, message.Status);
    Assert.Equal(2, message.Version);
    Assert.Empty(message.Changes);
  }

  [Theory(DisplayName = "Cancel: it should throw MessageCannotBeCancelledException when status is not pending.")]
  [InlineData(MessageStatus.Succeeded)]
  [InlineData(MessageStatus.Failed)]
  public void Given_NonPendingStatus_When_Cancel_Then_MessageCannotBeCancelledException(MessageStatus status)
  {
    Message message = CreateMessage(
      MessageId.NewId(null),
      CreateEmailSender(null),
      CreateTemplate(null),
      [CreateEmailRecipient()],
      _plainBody);
    if (status == MessageStatus.Succeeded)
    {
      message.Succeed();
    }
    else
    {
      message.Fail();
    }
    message.ClearChanges();

    MessageCannotBeCancelledException exception = Assert.Throws<MessageCannotBeCancelledException>(() => message.Cancel());

    Assert.Equal(status, exception.Data["Status"]);
    Assert.Equal(message.EntityId, exception.Data["MessageId"]);
    Assert.Equal(2, message.Version);
    Assert.Empty(message.Changes);
  }

  [Fact(DisplayName = "Succeed/Fail: it should update Status and raise the corresponding event.")]
  public void Given_Message_When_SucceedOrFail_Then_StatusUpdated()
  {
    Message message = CreateMessage(
      MessageId.NewId(null),
      CreateEmailSender(null),
      CreateTemplate(null),
      [CreateEmailRecipient()],
      _plainBody);
    message.ClearChanges();
    DateTime succeededOn = new(2026, 12, 12, 10, 0, 0, DateTimeKind.Utc);

    message.Succeed(succeededOn);
    Assert.Equal(MessageStatus.Succeeded, message.Status);
    Assert.Equal(2, message.Version);
    Assert.Equal(succeededOn, message.UpdatedOn);
    Assert.IsType<MessageSucceeded>(Assert.Single(message.Changes));

    message.ClearChanges();
    DateTime failedOn = new(2026, 12, 12, 11, 0, 0, DateTimeKind.Utc);
    message.Fail(failedOn);
    Assert.Equal(MessageStatus.Failed, message.Status);
    Assert.Equal(3, message.Version);
    Assert.Equal(failedOn, message.UpdatedOn);
    Assert.IsType<MessageFailed>(Assert.Single(message.Changes));
  }

  [Fact(DisplayName = "Delete: it should delete the message once and ignore subsequent calls.")]
  public void Given_Message_When_Delete_Then_DeletedOnce()
  {
    Message message = CreateMessage(
      MessageId.NewId(null),
      CreateEmailSender(null),
      CreateTemplate(null),
      [CreateEmailRecipient()],
      _plainBody);
    message.ClearChanges();
    DateTime deletedOn = new(2026, 12, 12, 9, 0, 0, DateTimeKind.Utc);

    message.Delete(deletedOn);
    Assert.True(message.IsDeleted);
    Assert.Equal(2, message.Version);
    Assert.Equal(deletedOn, message.UpdatedOn);
    Assert.IsType<MessageDeleted>(Assert.Single(message.Changes));

    message.ClearChanges();
    message.Delete();
    Assert.True(message.IsDeleted);
    Assert.Equal(2, message.Version);
    Assert.Empty(message.Changes);
  }

  [Fact(DisplayName = "Constructor: it should default ScheduledOn when omitted.")]
  public void Given_NullScheduledOn_When_Constructed_Then_ScheduledOnAssigned()
  {
    DateTime before = DateTime.Now;

    Message message = CreateMessage(
      MessageId.NewId(null),
      CreateEmailSender(null),
      CreateTemplate(null),
      [CreateEmailRecipient()],
      _plainBody);

    DateTime after = DateTime.Now;

    Assert.InRange(message.ScheduledOn, before, after);
    Assert.Equal(MessageStatus.Pending, message.Status);
  }

  private Message CreateMessage(
    MessageId id,
    Sender sender,
    Template template,
    IReadOnlyCollection<Recipient> recipients,
    TemplateContent body)
    => new(id, sender, recipients, template, _locale, body);

  private static Recipient CreateEmailRecipient()
    => new(RecipientType.To, new Email("ada@example.com"));

  private Sender CreateEmailSender(RealmId? realmId)
    => new(SenderId.NewId(realmId), new Email("no-reply@example.com"), new SendGridSettings("sg-key"));

  private Sender CreatePhoneSender(RealmId? realmId)
    => new(SenderId.NewId(realmId), new Phone("+15145550100", "CA"), new TwilioSettings("AC123", "token"));

  private Template CreateTemplate(RealmId? realmId)
    => new(TemplateId.NewId(realmId), new UniqueName(_uniqueNameSettings, "Welcome"), TemplateContent.PlainText("Hi"));
}
