using Krakenar.EventSourcing;

namespace Krakenar.Core.Users.Events;

public sealed record UserDeleted : DomainEvent, IDeleteEvent;
