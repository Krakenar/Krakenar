using FluentValidation;
using Krakenar.Contracts.Roles;
using Krakenar.Contracts.Search;
using Krakenar.Core.Roles.Validators;
using Logitar.CQRS;

namespace Krakenar.Core.Roles.Queries;

public record SearchRolesQuery(SearchRolesPayload Payload) : IQuery<SearchResults<RoleDto>>;

public class SearchRolesQueryHandler : IQueryHandler<SearchRolesQuery, SearchResults<RoleDto>>
{
  protected virtual IRoleQuerier RoleQuerier { get; }

  public SearchRolesQueryHandler(IRoleQuerier roleQuerier)
  {
    RoleQuerier = roleQuerier;
  }

  public virtual async Task<SearchResults<RoleDto>> HandleAsync(SearchRolesQuery query, CancellationToken cancellationToken)
  {
    SearchRolesPayload payload = query.Payload;
    new SearchRolesValidator().ValidateAndThrow(payload);

    return await RoleQuerier.SearchAsync(payload, cancellationToken);
  }
}
