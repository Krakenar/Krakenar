using Krakenar.Contracts.Messages;
using Krakenar.Contracts.Senders.Settings;
using Krakenar.Core.Messages;
using Krakenar.Core.Senders;
using MailKit.Security;
using MimeKit;
using MediaTypeNames = System.Net.Mime.MediaTypeNames;

namespace Krakenar.Infrastructure.Messages.SmtpProvider;

internal static class SmtpProviderHelper
{
  public static SecureSocketOptions GetSecureSocketOptions(SmtpSecurityMode security) => security switch
  {
    SmtpSecurityMode.Auto => SecureSocketOptions.Auto,
    SmtpSecurityMode.None => SecureSocketOptions.None,
    SmtpSecurityMode.SslOnConnect => SecureSocketOptions.SslOnConnect,
    SmtpSecurityMode.StartTls => SecureSocketOptions.StartTls,
    SmtpSecurityMode.StartTlsWhenAvailable => SecureSocketOptions.StartTlsWhenAvailable,
    _ => throw new ArgumentOutOfRangeException(nameof(security)),
  };

  public static MimeMessage ToMimeMessage(Message message, Sender sender, string decryptedBody)
  {
    MimeMessage mimeMessage = new();
    mimeMessage.From.Add(ToMailboxAddress(sender));

    if (message.Subject is not null)
    {
      mimeMessage.Subject = message.Subject.Value;
    }

    BodyBuilder bodyBuilder = new();
    switch (message.Body.Type)
    {
      case MediaTypeNames.Text.Plain:
        bodyBuilder.TextBody = decryptedBody;
        break;
      case MediaTypeNames.Text.Html:
        bodyBuilder.HtmlBody = decryptedBody;
        break;
      default:
        throw new ArgumentException($"The body type '{message.Body.Type}' is not supported.", nameof(message));
    }
    mimeMessage.Body = bodyBuilder.ToMessageBody();

    foreach (Recipient recipient in message.Recipients)
    {
      MailboxAddress address = ToMailboxAddress(recipient);
      switch (recipient.Type)
      {
        case RecipientType.Bcc:
          mimeMessage.Bcc.Add(address);
          break;
        case RecipientType.CC:
          mimeMessage.Cc.Add(address);
          break;
        case RecipientType.To:
          mimeMessage.To.Add(address);
          break;
        default:
          throw new RecipientTypeNotSupportedException(recipient.Type);
      }
    }

    return mimeMessage;
  }

  public static MailboxAddress ToMailboxAddress(Sender sender) => new(sender.DisplayName?.Value, sender.Email.Address);

  public static MailboxAddress ToMailboxAddress(Recipient recipient)
  {
    if (recipient.Email is null)
    {
      throw new ArgumentException("The email is required.", nameof(recipient));
    }

    return new MailboxAddress(recipient.DisplayName?.Value, recipient.Email.Address);
  }
}
