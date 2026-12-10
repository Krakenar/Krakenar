namespace Krakenar.Core.Roles.Events;

public sealed record RoleCreated(UniqueName UniqueName) : DomainEvent;
