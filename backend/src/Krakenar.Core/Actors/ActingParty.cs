using Krakenar.Core.Users;

namespace Krakenar.Core.Actors;

public sealed record ActingParty(ActorId Principal, UserId? Subject);
