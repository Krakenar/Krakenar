using Krakenar.Core.Roles;

namespace Krakenar.Core.Users.Events;

public sealed record UserRoleUnassigned(RoleId RoleId) : DomainEvent;
