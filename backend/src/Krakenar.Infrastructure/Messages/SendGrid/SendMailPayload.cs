using Krakenar.Core.Messages;
using Krakenar.Core.Senders;

namespace Krakenar.Infrastructure.Messages.SendGrid;

public record SendMailPayload
{
  [JsonPropertyName("personalizations")]
  public List<PersonalizationPayload> Personalizations { get; set; } = [];

  [JsonPropertyName("from")]
  public EmailPayload From { get; set; } = new();

  [JsonPropertyName("reply_to")]
  public EmailPayload? ReplyTo { get; set; }

  [JsonPropertyName("reply_to_list")]
  public List<EmailPayload>? ReplyToList { get; set; }

  [JsonPropertyName("subject")]
  public string Subject { get; set; } = string.Empty;

  [JsonPropertyName("content")]
  public List<ContentPayload> Contents { get; set; } = [];

  public static SendMailPayload Create(Message message, Sender sender, string decryptedBody)
  {
    SendMailPayload payload = new();

    payload.Personalizations.Add(PersonalizationPayload.Create(message));

    payload.From.Address = sender.Email.Address;
    payload.From.DisplayName = sender.DisplayName?.Value;

    if (message.Subject is not null)
    {
      payload.Subject = message.Subject.Value;
    }

    payload.Contents.Add(new ContentPayload(message.Body.Type, decryptedBody));

    return payload;
  }
}
