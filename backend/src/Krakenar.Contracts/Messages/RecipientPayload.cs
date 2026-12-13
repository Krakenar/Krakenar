using Krakenar.Contracts.Contacts;
using Krakenar.Contracts.Users;

namespace Krakenar.Contracts.Messages;

public record RecipientPayload
{
  public RecipientType Type { get; set; }

  public EmailPayload? Email { get; set; }
  public PhonePayload? Phone { get; set; }
  public string? DisplayName { get; set; }

  public Guid? UserId { get; set; }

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

  public RecipientPayload(UserDto user, RecipientType type = RecipientType.To) : this(user.Id, type)
  {
  }
  public RecipientPayload(Guid userId, RecipientType type = RecipientType.To)
  {
    Type = type;

    UserId = userId;
  }
}
