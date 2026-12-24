using Krakenar.Core.Messages;

namespace Krakenar.Infrastructure.Messages.SendGrid;

public record EmailPayload
{
  [JsonPropertyName("email")]
  public string Address { get; set; } = string.Empty;

  [JsonPropertyName("name")]
  public string? DisplayName { get; set; }

  public EmailPayload()
  {
  }

  public EmailPayload(string address, string? displayName = null)
  {
    Address = address;
    DisplayName = displayName;
  }

  public static EmailPayload Create(Recipient recipient)
  {
    if (recipient.Email is null)
    {
      throw new ArgumentException("The email is required.", nameof(recipient));
    }

    return new EmailPayload(recipient.Email.Address, recipient.DisplayName?.Value);
  }
}
