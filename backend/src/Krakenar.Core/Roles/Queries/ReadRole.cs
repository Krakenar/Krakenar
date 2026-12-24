using Krakenar.Contracts;
using Krakenar.Contracts.Roles;
using Krakenar.Core.Cqrs;

namespace Krakenar.Core.Roles.Queries;

public sealed record ReadRoleQuery(Guid? Id, string? UniqueName) : IQuery<RoleDto?>;

internal sealed class ReadRoleQueryHandler : IQueryHandler<ReadRoleQuery, RoleDto?>
{
  private readonly IRoleQuerier _roleQuerier;

  public ReadRoleQueryHandler(IRoleQuerier roleQuerier)
  {
    _roleQuerier = roleQuerier;
  }

  public async Task<RoleDto?> HandleAsync(ReadRoleQuery query, CancellationToken cancellationToken)
  {
    Dictionary<Guid, RoleDto> roles = new(capacity: 2);

    if (query.Id.HasValue)
    {
      RoleDto? role = await _roleQuerier.ReadAsync(query.Id.Value, cancellationToken);
      if (role is not null)
      {
        roles[role.Id] = role;
      }
    }

    if (!string.IsNullOrWhiteSpace(query.UniqueName))
    {
      RoleDto? role = await _roleQuerier.ReadAsync(query.UniqueName, cancellationToken);
      if (role is not null)
      {
        roles[role.Id] = role;
      }
    }

    if (roles.Count > 1)
    {
      throw TooManyResultsException<RoleDto>.ExpectedSingle(roles.Count);
    }

    return roles.Values.SingleOrDefault();
  }
}
