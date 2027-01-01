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
using Logitar;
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
      _plainBody));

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

  [Fact(DisplayName = "Constructor: it should create a phone message with a plain text body.")]
  public void Given_PhoneSenderAndPlainTextBody_When_Constructed_Then_MessageCreated()
  {
    Message message = CreateMessage(
      MessageId.NewId(null),
      CreatePhoneSender(null),
      CreateTemplate(null),
      [new Recipient(RecipientType.To, phone: new Phone("+15148454636", "CA"))],
      _plainBody);

    Assert.Equal(SenderProvider.Twilio, message.Sender.Provider);
    Assert.NotNull(message.Sender.Phone);
    Assert.Equal(MediaTypeNames.Text.Plain, message.Body.Type);
    Assert.Equal(_plainBody.Text, message.Body.Text);
    Assert.Equal(MessageStatus.Pending, message.Status);
  }

  [Fact(DisplayName = "Constructor: it should throw IncompatibleSenderKindException when content type does not match sender kind.")]
  public void Given_PhoneSenderAndHtmlBody_When_Constructed_Then_IncompatibleSenderKindException()
  {
    IncompatibleSenderKindException exception = Assert.Throws<IncompatibleSenderKindException>(() => CreateMessage(
      MessageId.NewId(null),
      CreatePhoneSender(null),
      CreateTemplate(null),
      [new Recipient(RecipientType.To, phone: new Phone("+15148454636", "CA"))],
      _htmlBody));

    Assert.Equal(SenderKind.Phone, exception.Data["SenderKind"]);
    Assert.Equal(MediaTypeNames.Text.Html, exception.Data["ContentType"]);
  }

  [Fact(DisplayName = "AreCompatible: it should accept email with plain/html and phone with plain only.")]
  public void Given_SenderKindAndContentType_When_AreCompatible_Then_Expected()
  {
    Assert.True(Message.AreCompatible(SenderKind.Email, MediaTypeNames.Text.Plain));
    Assert.True(Message.AreCompatible(SenderKind.Email, MediaTypeNames.Text.Html));
    Assert.True(Message.AreCompatible(SenderKind.Phone, MediaTypeNames.Text.Plain));
    Assert.False(Message.AreCompatible(SenderKind.Phone, MediaTypeNames.Text.Html));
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
    message.Process();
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
    Assert.Equal(3, message.Version);
    Assert.Empty(message.Changes);
  }

  [Fact(DisplayName = "Cancel: it should throw MessageCannotBeCancelledException when the message is processing.")]
  public void Given_ProcessingMessage_When_Cancel_Then_MessageCannotBeCancelledException()
  {
    Message message = CreateMessage(
      MessageId.NewId(null),
      CreateEmailSender(null),
      CreateTemplate(null),
      [CreateEmailRecipient()],
      _plainBody);
    message.Process();
    message.ClearChanges();

    MessageCannotBeCancelledException exception = Assert.Throws<MessageCannotBeCancelledException>(() => message.Cancel());

    Assert.Equal(MessageStatus.Processing, exception.Data["Status"]);
    Assert.Equal(MessageStatus.Processing, message.Status);
    Assert.Equal(2, message.Version);
    Assert.Empty(message.Changes);
  }

  [Fact(DisplayName = "Process: it should mark a pending message as processing.")]
  public void Given_PendingMessage_When_Process_Then_Processing()
  {
    Message message = CreateMessage(
      MessageId.NewId(null),
      CreateEmailSender(null),
      CreateTemplate(null),
      [CreateEmailRecipient()],
      _plainBody);
    message.ClearChanges();
    DateTime processingOn = new(2026, 12, 12, 9, 30, 0, DateTimeKind.Utc);

    message.Process(processingOn);

    Assert.Equal(MessageStatus.Processing, message.Status);
    Assert.Equal(2, message.Version);
    Assert.Equal(processingOn, message.UpdatedOn);
    Assert.IsType<MessageProcessing>(Assert.Single(message.Changes));
  }

  [Theory(DisplayName = "Process: it should throw InvalidOperationException when the message is not pending.")]
  [InlineData(MessageStatus.Processing)]
  [InlineData(MessageStatus.Succeeded)]
  [InlineData(MessageStatus.Failed)]
  [InlineData(MessageStatus.Cancelled)]
  public void Given_NonPendingMessage_When_Process_Then_InvalidOperationException(MessageStatus status)
  {
    Message message = CreateMessage(
      MessageId.NewId(null),
      CreateEmailSender(null),
      CreateTemplate(null),
      [CreateEmailRecipient()],
      _plainBody);
    switch (status)
    {
      case MessageStatus.Processing:
        message.Process();
        break;
      case MessageStatus.Succeeded:
        message.Process();
        message.Succeed();
        break;
      case MessageStatus.Failed:
        message.Process();
        message.Fail();
        break;
      case MessageStatus.Cancelled:
        message.Cancel();
        break;
    }
    long version = message.Version;
    message.ClearChanges();

    InvalidOperationException exception = Assert.Throws<InvalidOperationException>(() => message.Process());

    Assert.Equal("Only a pending message can be processed.", exception.Message);
    Assert.Equal(status, message.Status);
    Assert.Equal(version, message.Version);
    Assert.Empty(message.Changes);
  }

  [Fact(DisplayName = "Succeed: it should mark a processing message as succeeded and store result data.")]
  public void Given_ProcessingMessage_When_Succeed_Then_Succeeded()
  {
    Message message = CreateMessage(
      MessageId.NewId(null),
      CreateEmailSender(null),
      CreateTemplate(null),
      [CreateEmailRecipient()],
      _plainBody);
    message.Process();
    message.ClearChanges();
    DateTime succeededOn = new(2026, 12, 12, 10, 0, 0, DateTimeKind.Utc);
    Dictionary<string, string> data = new() { ["provider"] = "sendgrid", ["id"] = "abc" };

    message.Succeed(data, succeededOn);

    Assert.Equal(MessageStatus.Succeeded, message.Status);
    Assert.Equal(3, message.Version);
    Assert.Equal(succeededOn, message.UpdatedOn);
    Assert.Equal("sendgrid", message.ResultData["provider"]);
    Assert.Equal("abc", message.ResultData["id"]);
    MessageSucceeded @event = Assert.IsType<MessageSucceeded>(Assert.Single(message.Changes));
    Assert.Equal(data, @event.Data);
  }

  [Fact(DisplayName = "Fail: it should mark a processing message as failed and store result data.")]
  public void Given_ProcessingMessage_When_Fail_Then_Failed()
  {
    Message message = CreateMessage(
      MessageId.NewId(null),
      CreateEmailSender(null),
      CreateTemplate(null),
      [CreateEmailRecipient()],
      _plainBody);
    message.Process();
    message.ClearChanges();
    DateTime failedOn = new(2026, 12, 12, 11, 0, 0, DateTimeKind.Utc);
    Dictionary<string, string> data = new() { ["error"] = "rejected" };

    message.Fail(data, failedOn);

    Assert.Equal(MessageStatus.Failed, message.Status);
    Assert.Equal(3, message.Version);
    Assert.Equal(failedOn, message.UpdatedOn);
    Assert.Equal("rejected", message.ResultData["error"]);
    MessageFailed @event = Assert.IsType<MessageFailed>(Assert.Single(message.Changes));
    Assert.Equal(data, @event.Data);
  }

  [Fact(DisplayName = "Succeed: it should throw InvalidOperationException when the message is still pending.")]
  public void Given_PendingMessage_When_Succeed_Then_InvalidOperationException()
  {
    Message message = CreateMessage(
      MessageId.NewId(null),
      CreateEmailSender(null),
      CreateTemplate(null),
      [CreateEmailRecipient()],
      _plainBody);
    message.ClearChanges();

    InvalidOperationException exception = Assert.Throws<InvalidOperationException>(() => message.Succeed());

    Assert.Equal("Only a message being processed can succeed.", exception.Message);
    Assert.Equal(MessageStatus.Pending, message.Status);
    Assert.Equal(1, message.Version);
    Assert.Empty(message.Changes);
  }

  [Fact(DisplayName = "Fail: it should throw InvalidOperationException when the message is still pending.")]
  public void Given_PendingMessage_When_Fail_Then_InvalidOperationException()
  {
    Message message = CreateMessage(
      MessageId.NewId(null),
      CreateEmailSender(null),
      CreateTemplate(null),
      [CreateEmailRecipient()],
      _plainBody);
    message.ClearChanges();

    InvalidOperationException exception = Assert.Throws<InvalidOperationException>(() => message.Fail());

    Assert.Equal("Only a message being processed can fail.", exception.Message);
    Assert.Equal(MessageStatus.Pending, message.Status);
    Assert.Equal(1, message.Version);
    Assert.Empty(message.Changes);
  }

  [Fact(DisplayName = "Succeed: it should throw InvalidOperationException when the message already succeeded.")]
  public void Given_SucceededMessage_When_Succeed_Then_InvalidOperationException()
  {
    Message message = CreateMessage(
      MessageId.NewId(null),
      CreateEmailSender(null),
      CreateTemplate(null),
      [CreateEmailRecipient()],
      _plainBody);
    message.Process();
    message.Succeed();
    message.ClearChanges();

    InvalidOperationException exception = Assert.Throws<InvalidOperationException>(() => message.Succeed());

    Assert.Equal("Only a message being processed can succeed.", exception.Message);
    Assert.Equal(MessageStatus.Succeeded, message.Status);
    Assert.Equal(3, message.Version);
    Assert.Empty(message.Changes);
  }

  [Fact(DisplayName = "Fail: it should throw InvalidOperationException when the message already failed.")]
  public void Given_FailedMessage_When_Fail_Then_InvalidOperationException()
  {
    Message message = CreateMessage(
      MessageId.NewId(null),
      CreateEmailSender(null),
      CreateTemplate(null),
      [CreateEmailRecipient()],
      _plainBody);
    message.Process();
    message.Fail();
    message.ClearChanges();

    InvalidOperationException exception = Assert.Throws<InvalidOperationException>(() => message.Fail());

    Assert.Equal("Only a message being processed can fail.", exception.Message);
    Assert.Equal(MessageStatus.Failed, message.Status);
    Assert.Equal(3, message.Version);
    Assert.Empty(message.Changes);
  }

  [Fact(DisplayName = "Succeed: it should throw InvalidOperationException when the message already failed.")]
  public void Given_FailedMessage_When_Succeed_Then_InvalidOperationException()
  {
    Message message = CreateMessage(
      MessageId.NewId(null),
      CreateEmailSender(null),
      CreateTemplate(null),
      [CreateEmailRecipient()],
      _plainBody);
    message.Process();
    message.Fail();
    message.ClearChanges();

    InvalidOperationException exception = Assert.Throws<InvalidOperationException>(() => message.Succeed());

    Assert.Equal("Only a message being processed can succeed.", exception.Message);
    Assert.Equal(MessageStatus.Failed, message.Status);
    Assert.Equal(3, message.Version);
    Assert.Empty(message.Changes);
  }

  [Theory(DisplayName = "Succeed/Fail: it should throw InvalidOperationException when the message is cancelled.")]
  [InlineData(true)]
  [InlineData(false)]
  public void Given_CancelledMessage_When_SucceedOrFail_Then_InvalidOperationException(bool succeed)
  {
    Message message = CreateMessage(
      MessageId.NewId(null),
      CreateEmailSender(null),
      CreateTemplate(null),
      [CreateEmailRecipient()],
      _plainBody);
    message.Cancel();
    message.ClearChanges();

    InvalidOperationException exception = succeed
      ? Assert.Throws<InvalidOperationException>(() => message.Succeed())
      : Assert.Throws<InvalidOperationException>(() => message.Fail());

    Assert.Equal(succeed ? "Only a message being processed can succeed." : "Only a message being processed can fail.", exception.Message);
    Assert.Equal(MessageStatus.Cancelled, message.Status);
    Assert.Equal(2, message.Version);
    Assert.Empty(message.Changes);
  }

  [Fact(DisplayName = "Succeed: it should leave ResultData empty when no provider data is supplied.")]
  public void Given_NullData_When_Succeed_Then_ResultDataEmpty()
  {
    Message message = CreateMessage(
      MessageId.NewId(null),
      CreateEmailSender(null),
      CreateTemplate(null),
      [CreateEmailRecipient()],
      _plainBody);
    message.Process();
    message.ClearChanges();

    message.Succeed();

    Assert.Equal(MessageStatus.Succeeded, message.Status);
    Assert.Empty(message.ResultData);
    MessageSucceeded @event = Assert.IsType<MessageSucceeded>(Assert.Single(message.Changes));
    Assert.Null(@event.Data);
  }

  [Fact(DisplayName = "Fail: it should leave ResultData empty when no provider data is supplied.")]
  public void Given_NullData_When_Fail_Then_ResultDataEmpty()
  {
    Message message = CreateMessage(
      MessageId.NewId(null),
      CreateEmailSender(null),
      CreateTemplate(null),
      [CreateEmailRecipient()],
      _plainBody);
    message.Process();
    message.ClearChanges();

    message.Fail();

    Assert.Equal(MessageStatus.Failed, message.Status);
    Assert.Empty(message.ResultData);
    MessageFailed @event = Assert.IsType<MessageFailed>(Assert.Single(message.Changes));
    Assert.Null(@event.Data);
  }

  [Theory(DisplayName = "Process: it should keep the supplied occurrence time, including unspecified and local kinds.")]
  [InlineData(DateTimeKind.Utc)]
  [InlineData(DateTimeKind.Unspecified)]
  [InlineData(DateTimeKind.Local)]
  public void Given_OccurrenceKind_When_Process_Then_UpdatedOnPreserved(DateTimeKind kind)
  {
    Message message = CreateMessage(
      MessageId.NewId(null),
      CreateEmailSender(null),
      CreateTemplate(null),
      [CreateEmailRecipient()],
      _plainBody);
    message.ClearChanges();
    DateTime processingOn = new(2026, 12, 12, 9, 30, 0, kind);

    message.Process(processingOn);

    Assert.Equal(processingOn, message.UpdatedOn);
    Assert.Equal(kind, message.UpdatedOn.Kind);
    Assert.Equal(processingOn, Assert.Single(message.Changes).OccurredOn);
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
    DateTime before = DateTime.Now.AsUniversalTime();

    Message message = CreateMessage(
      MessageId.NewId(null),
      CreateEmailSender(null),
      CreateTemplate(null),
      [CreateEmailRecipient()],
      _plainBody);

    DateTime after = DateTime.Now.AsUniversalTime();

    Assert.InRange(message.ScheduledOn, before, after);
    Assert.Equal(DateTimeKind.Utc, message.ScheduledOn.Kind);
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

  private static Sender CreateEmailSender(RealmId? realmId)
    => new(SenderId.NewId(realmId), new Email("no-reply@example.com"), new SendGridSettings("sg-key"));

  private static Sender CreatePhoneSender(RealmId? realmId)
    => new(SenderId.NewId(realmId), new Phone("+15145550100", "CA"), new TwilioSettings("AC123", "token"));

  private Template CreateTemplate(RealmId? realmId)
    => new(TemplateId.NewId(realmId), new UniqueName(_uniqueNameSettings, "Welcome"), TemplateContent.PlainText("Hi"));
}
