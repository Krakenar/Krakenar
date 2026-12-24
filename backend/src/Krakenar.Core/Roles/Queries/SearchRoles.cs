using FluentValidation;
using Krakenar.Contracts.Roles;
using Krakenar.Contracts.Search;
using Krakenar.Core.Cqrs;
using Krakenar.Core.Roles.Validators;

namespace Krakenar.Core.Roles.Queries;

public sealed record SearchRolesQuery(SearchRolesPayload Payload) : IQuery<SearchResults<RoleDto>>;

internal sealed class SearchRolesQueryHandler : IQueryHandler<SearchRolesQuery, SearchResults<RoleDto>>
{
  private readonly IRoleQuerier _roleQuerier;

  public SearchRolesQueryHandler(IRoleQuerier roleQuerier)
  {
    _roleQuerier = roleQuerier;
  }

  public async Task<SearchResults<RoleDto>> HandleAsync(SearchRolesQuery query, CancellationToken cancellationToken)
  {
    SearchRolesPayload payload = query.Payload;
    new SearchRolesValidator().ValidateAndThrow(payload);

    return await _roleQuerier.SearchAsync(payload, cancellationToken);
  }
}
