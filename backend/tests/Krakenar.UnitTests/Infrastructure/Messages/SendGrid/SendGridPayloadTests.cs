using Krakenar.Contracts.Messages;
using Krakenar.Core;
using Krakenar.Core.Contacts;
using Krakenar.Core.Localization;
using Krakenar.Core.Messages;
using Krakenar.Core.Senders;
using Krakenar.Core.Senders.Settings;
using Krakenar.Core.Settings;
using Krakenar.Core.Templates;
using MediaTypeNames = System.Net.Mime.MediaTypeNames;

namespace Krakenar.Infrastructure.Messages.SendGrid;

[Trait(Traits.Category, Categories.Unit)]
public class SendGridPayloadTests
{
  private readonly UniqueNameSettings _uniqueNameSettings = new();
  private readonly Locale _locale = new("en");

  [Fact(DisplayName = "SendMailPayload.Create: it should map sender, subject, body, and recipients.")]
  public void Given_EmailMessage_When_Create_Then_PayloadMapped()
  {
    Sender sender = new(SenderId.NewId(realmId: null), new Email("no-reply@example.com"), new SendGridSettings("sg-key"));
    sender.Update(new Contracts.Optional<DisplayName>(new DisplayName("Krakenar")), description: null);
    Message message = CreateMessage(
      sender,
      subject: "Welcome",
      body: TemplateContent.Html("<p>Hello</p>"),
      recipients:
      [
        new Recipient(RecipientType.To, new Email("ada@example.com"), displayName: new DisplayName("Ada")),
        new Recipient(RecipientType.CC, new Email("grace@example.com")),
        new Recipient(RecipientType.Bcc, new Email("alan@example.com"))
      ]);

    SendMailPayload payload = SendMailPayload.Create(message, sender, "<p>Hello</p>");

    Assert.Equal("no-reply@example.com", payload.From.Address);
    Assert.Equal("Krakenar", payload.From.DisplayName);
    Assert.Equal("Welcome", payload.Subject);
    ContentPayload content = Assert.Single(payload.Contents);
    Assert.Equal(MediaTypeNames.Text.Html, content.Type);
    Assert.Equal("<p>Hello</p>", content.Value);

    PersonalizationPayload personalization = Assert.Single(payload.Personalizations);
    EmailPayload to = Assert.Single(personalization.To);
    Assert.Equal("ada@example.com", to.Address);
    Assert.Equal("Ada", to.DisplayName);
    Assert.Equal("grace@example.com", Assert.Single(personalization.CC!).Address);
    Assert.Equal("alan@example.com", Assert.Single(personalization.Bcc!).Address);
  }

  [Fact(DisplayName = "SendMailPayload.Create: it should leave subject empty when the message has no subject.")]
  public void Given_NoSubject_When_Create_Then_SubjectEmpty()
  {
    Sender sender = new(SenderId.NewId(realmId: null), new Email("no-reply@example.com"), new SendGridSettings("sg-key"));
    Message message = CreateMessage(sender, subject: null);

    SendMailPayload payload = SendMailPayload.Create(message, sender, "Hello Ada");

    Assert.Equal(string.Empty, payload.Subject);
    Assert.Null(payload.From.DisplayName);
  }

  [Fact(DisplayName = "EmailPayload.Create: it should throw ArgumentException when the recipient has no email.")]
  public void Given_PhoneRecipient_When_Create_Then_ArgumentException()
  {
    Recipient recipient = new(RecipientType.To, phone: new Phone("+15148454636", "CA"));

    ArgumentException exception = Assert.Throws<ArgumentException>(() => EmailPayload.Create(recipient));

    Assert.Equal("recipient", exception.ParamName);
  }

  private Message CreateMessage(
    Sender sender,
    string? subject = "Welcome",
    TemplateContent? body = null,
    IReadOnlyCollection<Recipient>? recipients = null)
  {
    Template template = new(TemplateId.NewId(realmId: null), new UniqueName(_uniqueNameSettings, "Welcome"), TemplateContent.PlainText("Hi"));
    TemplateContent content = body ?? TemplateContent.PlainText("Hello Ada");
    return new Message(
      MessageId.NewId(realmId: null),
      sender,
      recipients ?? [new Recipient(RecipientType.To, new Email("ada@example.com"))],
      template,
      _locale,
      content,
      subject: subject is null ? null : new TemplateSubject(subject));
  }
}
