using Krakenar.EventSourcing;

namespace Krakenar.Core.Users.Events;

public sealed record UserIdentifierRemoved(Identifier Key) : DomainEvent;
