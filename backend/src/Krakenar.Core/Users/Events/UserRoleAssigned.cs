using Krakenar.Core.Roles;

namespace Krakenar.Core.Users.Events;

public sealed record UserRoleAssigned(RoleId RoleId) : DomainEvent;
