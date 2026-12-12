using Krakenar.Contracts.Contacts;

namespace Krakenar.Contracts.Messages;

public record RecipientPayload
{
  public RecipientType Type { get; set; }

  public EmailPayload? Email { get; set; }
  public PhonePayload? Phone { get; set; }
  public string? DisplayName { get; set; }

  public string? User { get; set; }

  public RecipientPayload()
  {
  }

  public RecipientPayload(EmailPayload email, string? displayName = null, RecipientType type = RecipientType.To)
  {
    Type = type;

    Email = email;
    DisplayName = displayName;
  }

  public RecipientPayload(PhonePayload phone, string? displayName = null, RecipientType type = RecipientType.To)
  {
    Type = type;

    Phone = phone;
    DisplayName = displayName;
  }

  public RecipientPayload(string user, RecipientType type = RecipientType.To)
  {
    Type = type;

    User = user;
  }
}
