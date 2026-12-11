using Krakenar.Contracts.Contacts;
using Krakenar.Contracts.Senders.Settings;

namespace Krakenar.Contracts.Senders;

public record UpdateSenderPayload
{
  public EmailPayload? Email { get; set; }
  public PhonePayload? Phone { get; set; }
  public Optional<string>? DisplayName { get; set; }
  public Optional<string>? Description { get; set; }

  public MailgunSettingsDto? Mailgun { get; set; }
  public SendGridSettingsDto? SendGrid { get; set; }
  public SmtpProviderSettingsDto? SmtpProvider { get; set; }
  public TwilioSettingsDto? Twilio { get; set; }
}
