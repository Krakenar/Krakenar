using Krakenar.Contracts.Roles;
using Logitar.CQRS;

namespace Krakenar.Core.Roles.Queries;

public record ReadRoleQuery(Guid? Id, string? UniqueName) : IQuery<RoleDto?>;

public class ReadRoleQueryHandler : IQueryHandler<ReadRoleQuery, RoleDto?>
{
  protected virtual IRoleQuerier RoleQuerier { get; }

  public ReadRoleQueryHandler(IRoleQuerier roleQuerier)
  {
    RoleQuerier = roleQuerier;
  }

  public virtual async Task<RoleDto?> HandleAsync(ReadRoleQuery query, CancellationToken cancellationToken)
  {
    Dictionary<Guid, RoleDto> roles = new(capacity: 2);

    if (query.Id.HasValue)
    {
      RoleDto? role = await RoleQuerier.ReadAsync(query.Id.Value, cancellationToken);
      if (role is not null)
      {
        roles[role.Id] = role;
      }
    }

    if (!string.IsNullOrWhiteSpace(query.UniqueName))
    {
      RoleDto? role = await RoleQuerier.ReadAsync(query.UniqueName, cancellationToken);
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
