using Krakenar.Contracts;
using Krakenar.Contracts.Contacts;
using Krakenar.Contracts.Users;
using Logitar.CQRS;

namespace Krakenar.Core.Users.Queries;

public record ReadUserQuery(Guid? Id, string? UniqueName, CustomIdentifierDto? CustomIdentifier) : IQuery<UserDto?>;

public class ReadUserQueryHandler : IQueryHandler<ReadUserQuery, UserDto?>
{
  protected virtual IApplicationContext ApplicationContext { get; }
  protected virtual IUserQuerier UserQuerier { get; }

  public ReadUserQueryHandler(IApplicationContext applicationContext, IUserQuerier userQuerier)
  {
    ApplicationContext = applicationContext;
    UserQuerier = userQuerier;
  }

  public virtual async Task<UserDto?> HandleAsync(ReadUserQuery query, CancellationToken cancellationToken)
  {
    Dictionary<Guid, UserDto> users = new(capacity: 3);

    if (query.Id.HasValue)
    {
      UserDto? user = await UserQuerier.ReadAsync(query.Id.Value, cancellationToken);
      if (user is not null)
      {
        users[user.Id] = user;
      }
    }

    if (!string.IsNullOrWhiteSpace(query.UniqueName))
    {
      UserDto? user = await UserQuerier.ReadAsync(query.UniqueName, cancellationToken);
      if (user is not null)
      {
        users[user.Id] = user;
      }
      else if (ApplicationContext.RequireUniqueEmail)
      {
        EmailPayload email = new(query.UniqueName);
        IReadOnlyCollection<UserDto> usersByEmail = await UserQuerier.ReadAsync(email, cancellationToken);
        if (usersByEmail.Count == 1)
        {
          user = usersByEmail.Single();
          users[user.Id] = user;
        }
      }
    }

    if (query.CustomIdentifier is not null)
    {
      UserDto? user = await UserQuerier.ReadAsync(query.CustomIdentifier, cancellationToken);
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
