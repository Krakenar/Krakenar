using Krakenar.Core.Contacts;
using Krakenar.Core.Messages;
using Krakenar.Core.Senders;
using MediaTypeNames = System.Net.Mime.MediaTypeNames;

namespace Krakenar.Infrastructure.Messages.Twilio;

internal static class TwilioHelper
{
  public static FormUrlEncodedContent CreateContent(Message message, Sender sender, string decryptedBody)
  {
    if (message.Recipients.Count != 1)
    {
      throw new ArgumentException("A Twilio message must have exactly one recipient.", nameof(message));
    }
    if (message.Body.Type != MediaTypeNames.Text.Plain)
    {
      throw new ArgumentException($"The message body type '{message.Body.Type}' is not supported by Twilio.", nameof(message));
    }

    Recipient recipient = message.Recipients.Single();
    if (recipient.Phone is null)
    {
      throw new InvalidOperationException("The recipient phone is required.");
    }

    Dictionary<string, string> data = new()
    {
      ["From"] = sender.Phone.FormatToE164(),
      ["To"] = recipient.Phone.FormatToE164(),
      ["Body"] = decryptedBody
    };
    return new FormUrlEncodedContent(data);
  }
}
