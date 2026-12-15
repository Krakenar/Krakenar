using Krakenar.Contracts.Contacts;

namespace Krakenar.Contracts.Messages;

public class RecipientDto
{
  public Guid Id { get; set; }

  public RecipientType Type { get; set; }

  public EmailDto? Email { get; set; }
  public PhoneDto? Phone { get; set; }
  public string? DisplayName { get; set; }

  public Guid? UserId { get; set; }
  public string? PictureUrl { get; set; }

  public override bool Equals(object? obj) => obj is RecipientDto recipient && recipient.Id == Id;
  public override int GetHashCode() => Id.GetHashCode();
  public override string ToString() => $"{base.ToString()} (Id={Id})";
}
