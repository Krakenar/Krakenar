using Krakenar.Contracts.Search;

namespace Krakenar.Contracts.Sessions;

public record SearchSessionsPayload : SearchPayload<SessionSort>
{
  public Guid? UserId { get; set; }
  public bool? IsPersistent { get; set; }
  public bool? IsActive { get; set; }
}
