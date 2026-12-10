using Krakenar.EventSourcing;

namespace Krakenar.Core.Roles.Events;

public sealed record RoleUniqueNameChanged(UniqueName UniqueName) : DomainEvent;
