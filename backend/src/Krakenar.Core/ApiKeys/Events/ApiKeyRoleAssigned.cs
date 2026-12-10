using Krakenar.Core.Roles;

namespace Krakenar.Core.ApiKeys.Events;

public sealed record ApiKeyRoleAssigned(RoleId RoleId) : DomainEvent;
