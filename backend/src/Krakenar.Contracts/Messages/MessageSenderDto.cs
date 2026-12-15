using Krakenar.Contracts.Contacts;
using Krakenar.Contracts.Senders;

namespace Krakenar.Contracts.Messages;

public record MessageSenderDto
{
  public Guid? Id { get; set; }

  public SenderKind Kind { get; set; }
  public bool IsDefault { get; set; }

  public EmailDto? Email { get; set; }
  public PhoneDto? Phone { get; set; }
  public string? DisplayName { get; set; }

  public SenderProvider Provider { get; set; }
}
