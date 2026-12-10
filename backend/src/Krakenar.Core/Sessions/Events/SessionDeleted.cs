using Krakenar.EventSourcing;

namespace Krakenar.Core.Sessions.Events;

public sealed record SessionDeleted : DomainEvent, IDeleteEvent;
