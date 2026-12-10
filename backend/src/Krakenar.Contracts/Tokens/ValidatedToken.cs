using Krakenar.Contracts.Contacts;

namespace Krakenar.Contracts.Tokens;

public record ValidatedToken
{
  public string? Subject { get; set; }
  public EmailDto? Email { get; set; }
  public List<ClaimDto> Claims { get; set; } = [];
}
