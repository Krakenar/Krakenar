using Krakenar.Contracts.Messages;
using Krakenar.Core.Contacts;
using Krakenar.Core.Localization;
using Krakenar.Core.Senders;
using Krakenar.Core.Senders.Settings;
using Krakenar.Core.Settings;
using Krakenar.Core.Templates;

namespace Krakenar.Core.Messages;

[Trait(Traits.Category, Categories.Unit)]
public class MessageCannotBeCancelledExceptionTests
{
  [Fact(DisplayName = "ctor: it should set message identifiers and status.")]
  public void Given_Message_When_Constructed_Then_DataSet()
  {
    UniqueNameSettings uniqueNameSettings = new();
    MessageId id = MessageId.NewId(null);
    Sender sender = new(SenderId.NewId(null), new Email("no-reply@example.com"), new SendGridSettings("sg-key"));
    Template template = new(TemplateId.NewId(null), new UniqueName(uniqueNameSettings, "Welcome"), TemplateContent.PlainText("Hi"));
    Message message = new(
      id,
      sender,
      [new Recipient(RecipientType.To, new Email("ada@example.com"))],
      template,
      new Locale("en"),
      TemplateContent.PlainText("Body"));
    message.Process();
    message.Succeed();

    MessageCannotBeCancelledException exception = new(message);

    Assert.Null(exception.Data["RealmId"]);
    Assert.Equal(id.EntityId, exception.Data["MessageId"]);
    Assert.Equal(MessageStatus.Succeeded, exception.Data["Status"]);
    Assert.Contains(MessageStatus.Pending.ToString(), exception.Message);
  }
}
