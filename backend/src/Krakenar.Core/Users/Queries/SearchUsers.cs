using FluentValidation;
using Krakenar.Contracts.Search;
using Krakenar.Contracts.Users;
using Krakenar.Core.Cqrs;
using Krakenar.Core.Users.Validators;

namespace Krakenar.Core.Users.Queries;

public sealed record SearchUsersQuery(SearchUsersPayload Payload) : IQuery<SearchResults<UserDto>>;

internal sealed class SearchUsersQueryHandler : IQueryHandler<SearchUsersQuery, SearchResults<UserDto>>
{
  private readonly IUserQuerier _userQuerier;

  public SearchUsersQueryHandler(IUserQuerier userQuerier)
  {
    _userQuerier = userQuerier;
  }

  public async Task<SearchResults<UserDto>> HandleAsync(SearchUsersQuery query, CancellationToken cancellationToken)
  {
    SearchUsersPayload payload = query.Payload;
    new SearchUsersValidator().ValidateAndThrow(payload);

    return await _userQuerier.SearchAsync(payload, cancellationToken);
  }
}
