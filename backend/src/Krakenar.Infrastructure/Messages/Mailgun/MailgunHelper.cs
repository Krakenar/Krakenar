using Krakenar.Contracts.Messages;
using Krakenar.Core.Messages;
using Krakenar.Core.Senders;
using Krakenar.Core.Templates;
using MediaTypeNames = System.Net.Mime.MediaTypeNames;

namespace Krakenar.Infrastructure.Messages.Mailgun;

internal static class MailgunHelper
{
  public static MultipartFormDataContent CreateContent(Message message, Sender sender, string bodyDecrypted)
  {
    MultipartFormDataContent content = [];

    MailAddress from = new(sender.Email.Address, sender.DisplayName?.Value);
    content.Add(new StringContent(from.ToString()), "from");

    if (message.Subject is not null)
    {
      content.Add(new StringContent(message.Subject.Value), "subject");
    }

    content.Add(new StringContent(bodyDecrypted), GetBodyType(message.Body));

    foreach (Recipient recipient in message.Recipients)
    {
      if (recipient.Email is null)
      {
        throw new ArgumentException("The email is required.", nameof(message));
      }
      MailAddress address = new(recipient.Email.Address, recipient.DisplayName?.Value);
      switch (recipient.Type)
      {
        case RecipientType.Bcc:
          content.Add(new StringContent(address.ToString()), "bcc");
          break;
        case RecipientType.CC:
          content.Add(new StringContent(address.ToString()), "cc");
          break;
        case RecipientType.To:
          content.Add(new StringContent(address.ToString()), "to");
          break;
        default:
          throw new NotSupportedException($"The recipient type '{recipient.Type}' is not supported."); // TODO(fpion): refactor
      }
    }

    return content;
  }

  private static string GetBodyType(TemplateContent body) => body.Type switch
  {
    MediaTypeNames.Text.Html => "html",
    MediaTypeNames.Text.Plain => "text",
    _ => throw new NotSupportedException($"The body type '{body.Type}' is not supported."),
  };
}
