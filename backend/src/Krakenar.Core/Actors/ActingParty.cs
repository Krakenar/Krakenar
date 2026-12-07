using Krakenar.Contracts.Actors;
using Krakenar.Contracts.Users;

namespace Krakenar.Core.Actors;

public record ActingParty(ActorDto Principal, UserDto? Subject);
