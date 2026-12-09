namespace Krakenar.EventSourcing;

public sealed record ActingParty(ActorId Principal, ActorId? Subject); // TODO(fpion): Subject should be a UserId
