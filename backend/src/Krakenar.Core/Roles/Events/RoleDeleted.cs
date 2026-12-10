using Krakenar.EventSourcing;

namespace Krakenar.Core.Roles.Events;

public sealed record RoleDeleted : DomainEvent, IDeleteEvent;
