using Krakenar.Core.Roles;
using Krakenar.EventSourcing;

namespace Krakenar.Core.Users.Events;

public sealed record UserRoleAssigned(RoleId RoleId) : DomainEvent;
