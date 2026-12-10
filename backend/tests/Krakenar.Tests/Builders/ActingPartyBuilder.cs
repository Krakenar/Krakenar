using Krakenar.Core.Actors;
using Krakenar.Core.Users;

namespace Krakenar.Builders;

public class ActingPartyBuilder
{
  private ActorId? _principal;
  private UserId? _subject;

  public ActingPartyBuilder WithPrincipal(ActorId principal)
  {
    _principal = principal;
    return this;
  }

  public ActingPartyBuilder WithSubject(UserId? subject)
  {
    _subject = subject;
    return this;
  }

  public ActingParty Build()
  {
    ActorId principal = _principal ?? new ActorId(UserId.NewId(null));
    return new ActingParty(principal, _subject);
  }
}
