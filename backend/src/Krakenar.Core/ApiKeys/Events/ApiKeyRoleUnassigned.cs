using Krakenar.Core.Roles;

namespace Krakenar.Core.ApiKeys.Events;

public sealed record ApiKeyRoleUnassigned(RoleId RoleId) : DomainEvent;
