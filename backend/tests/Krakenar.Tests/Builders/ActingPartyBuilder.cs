using Krakenar.Contracts.Actors;
using Krakenar.Contracts.Users;
using Krakenar.Core.Actors;

namespace Krakenar.Builders;

public class ActingPartyBuilder
{
  private ActorDto? _principal;
  private UserDto? _subject;
  private bool _subjectSet;

  public ActingPartyBuilder WithPrincipal(ActorDto principal)
  {
    _principal = principal;
    return this;
  }

  public ActingPartyBuilder WithSubject(UserDto? subject)
  {
    _subject = subject;
    _subjectSet = true;
    return this;
  }

  public ActingParty Build()
  {
    ActorDto principal = _principal ?? new ActorDtoBuilder().AsSystem().Build();
    return new ActingParty(principal, _subjectSet ? _subject : null);
  }
}
