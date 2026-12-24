using Krakenar.Contracts;
using Krakenar.Contracts.Contacts;
using Krakenar.Contracts.Users;
using Krakenar.Core.Cqrs;

namespace Krakenar.Core.Users.Queries;

public sealed record ReadUserQuery(Guid? Id, string? UniqueName, CustomIdentifierDto? CustomIdentifier) : IQuery<UserDto?>;

internal sealed class ReadUserQueryHandler : IQueryHandler<ReadUserQuery, UserDto?>
{
  private readonly IApplicationContext _applicationContext;
  private readonly IUserQuerier _userQuerier;

  public ReadUserQueryHandler(IApplicationContext applicationContext, IUserQuerier userQuerier)
  {
    _applicationContext = applicationContext;
    _userQuerier = userQuerier;
  }

  public async Task<UserDto?> HandleAsync(ReadUserQuery query, CancellationToken cancellationToken)
  {
    Dictionary<Guid, UserDto> users = new(capacity: 3);

    if (query.Id.HasValue)
    {
      UserDto? user = await _userQuerier.ReadAsync(query.Id.Value, cancellationToken);
      if (user is not null)
      {
        users[user.Id] = user;
      }
    }

    if (!string.IsNullOrWhiteSpace(query.UniqueName))
    {
      UserDto? user = await _userQuerier.ReadAsync(query.UniqueName, cancellationToken);
      if (user is not null)
      {
        users[user.Id] = user;
      }
      else if (_applicationContext.RequireUniqueEmail)
      {
        EmailPayload email = new(query.UniqueName);
        IReadOnlyCollection<UserDto> usersByEmail = await _userQuerier.ReadAsync(email, cancellationToken);
        if (usersByEmail.Count == 1)
        {
          user = usersByEmail.Single();
          users[user.Id] = user;
        }
      }
    }

    if (query.CustomIdentifier is not null)
    {
      UserDto? user = await _userQuerier.ReadAsync(query.CustomIdentifier, cancellationToken);
      if (user is not null)
      {
        users[user.Id] = user;
      }
    }

    if (users.Count > 1)
    {
      throw TooManyResultsException<UserDto>.ExpectedSingle(users.Count);
    }

    return users.Values.SingleOrDefault();
  }
}
