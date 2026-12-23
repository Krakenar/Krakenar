using Krakenar.Contracts.Messages;
using Krakenar.Core.Messages;

namespace Krakenar.Infrastructure.Messages.SendGrid;

public record PersonalizationPayload
{
  [JsonPropertyName("from")]
  public EmailPayload? From { get; set; }

  [JsonPropertyName("to")]
  public List<EmailPayload> To { get; set; } = [];

  [JsonPropertyName("cc")]
  public List<EmailPayload>? CC { get; set; }

  [JsonPropertyName("bcc")]
  public List<EmailPayload>? Bcc { get; set; }

  [JsonPropertyName("subject")]
  public string? Subject { get; set; }

  public static PersonalizationPayload Create(Message message)
  {
    PersonalizationPayload payload = new();

    foreach (Recipient recipient in message.Recipients)
    {
      EmailPayload email = EmailPayload.Create(recipient);
      switch (recipient.Type)
      {
        case RecipientType.Bcc:
          payload.Bcc ??= [];
          payload.Bcc.Add(email);
          break;
        case RecipientType.CC:
          payload.CC ??= [];
          payload.CC.Add(email);
          break;
        case RecipientType.To:
          payload.To.Add(email);
          break;
        default:
          throw new NotSupportedException($"The recipient type '{recipient.Type}' is not supported."); // TODO(fpion): refactor
      }
    }

    return payload;
  }
}
