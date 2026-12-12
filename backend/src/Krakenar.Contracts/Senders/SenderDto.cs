using Krakenar.Contracts.Actors;
using Krakenar.Contracts.Contacts;
using Krakenar.Contracts.Realms;
using Krakenar.Contracts.Senders.Settings;

namespace Krakenar.Contracts.Senders;

public class SenderDto : IAggregateDto
{
  public Guid Id { get; set; }
  public long Version { get; set; }

  public RealmDto? Realm { get; set; }

  public SenderKind Kind { get; set; }
  public bool IsDefault { get; set; }

  public EmailDto? Email { get; set; }
  public PhoneDto? Phone { get; set; }
  public string? DisplayName { get; set; }
  public string? Description { get; set; }

  public SenderProvider Provider { get; set; }
  public MailgunSettingsDto? Mailgun { get; set; }
  public SendGridSettingsDto? SendGrid { get; set; }
  public SmtpProviderSettingsDto? SmtpProvider { get; set; }
  public TwilioSettingsDto? Twilio { get; set; }

  public ActorDto CreatedBy { get; set; } = new();
  public DateTime CreatedOn { get; set; }

  public ActorDto UpdatedBy { get; set; } = new();
  public DateTime UpdatedOn { get; set; }

  public override bool Equals(object? obj) => obj is SenderDto sender && sender.Realm?.Id == Realm?.Id && sender.Id == Id;
  public override int GetHashCode() => HashCode.Combine(Realm?.Id, Id);
  public override string ToString()
  {
    StringBuilder value = new();
    if (DisplayName is not null)
    {
      value.Append(DisplayName).Append(" <");
    }
    switch (Kind)
    {
      case SenderKind.Email:
        value.Append(Email?.Address);
        break;
      case SenderKind.Phone:
        value.Append(Phone?.E164Formatted);
        break;
      default:
        throw new SenderKindNotSupportedException(Kind);
    }
    if (DisplayName is not null)
    {
      value.Append('>');
    }
    return value.ToString();
  }
}
