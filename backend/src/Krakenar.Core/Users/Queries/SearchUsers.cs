using FluentValidation;
using Krakenar.Contracts.Search;
using Krakenar.Contracts.Users;
using Krakenar.Core.Users.Validators;
using Logitar.CQRS;

namespace Krakenar.Core.Users.Queries;

public record SearchUsersQuery(SearchUsersPayload Payload) : IQuery<SearchResults<UserDto>>;

public class SearchUsersQueryHandler : IQueryHandler<SearchUsersQuery, SearchResults<UserDto>>
{
  protected virtual IUserQuerier UserQuerier { get; }

  public SearchUsersQueryHandler(IUserQuerier userQuerier)
  {
    UserQuerier = userQuerier;
  }

  public virtual async Task<SearchResults<UserDto>> HandleAsync(SearchUsersQuery query, CancellationToken cancellationToken)
  {
    SearchUsersPayload payload = query.Payload;
    new SearchUsersValidator().ValidateAndThrow(payload);

    return await UserQuerier.SearchAsync(payload, cancellationToken);
  }
}
