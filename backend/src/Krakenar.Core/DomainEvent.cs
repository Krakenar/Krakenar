using Krakenar.Core.Actors;
using Krakenar.Core.Users;

namespace Krakenar.Core;

public abstract record DomainEvent
{
  public long Version { get; set; }
  public DateTime OccurredOn { get; set; }
  public ActorId? Principal { get; set; }
  public UserId? Subject { get; set; }
}
