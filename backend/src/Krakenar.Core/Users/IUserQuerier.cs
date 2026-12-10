using Krakenar.Contracts;
using Krakenar.Contracts.Contacts;
using Krakenar.Contracts.Search;
using Krakenar.Contracts.Users;

namespace Krakenar.Core.Users;

public interface IUserQuerier
{
  Task<Guid?> FindIdAsync(string uniqueName, CancellationToken cancellationToken = default);
  Task<Guid?> FindIdAsync(CustomIdentifierDto customIdentifier, CancellationToken cancellationToken = default);
  Task<IReadOnlyCollection<Guid>> FindIdsAsync(IEmail email, CancellationToken cancellationToken = default);

  Task<UserDto> ReadAsync(UserAggregate user, CancellationToken cancellationToken = default);
  Task<UserDto> ReadAsync(User user, CancellationToken cancellationToken = default);
  Task<UserDto?> ReadAsync(Guid id, CancellationToken cancellationToken = default);
  Task<UserDto?> ReadAsync(string uniqueName, CancellationToken cancellationToken = default);
  Task<UserDto?> ReadAsync(CustomIdentifierDto customIdentifier, CancellationToken cancellationToken = default);
  Task<IReadOnlyCollection<UserDto>> ReadAsync(IEmail email, CancellationToken cancellationToken = default);

  Task<SearchResults<UserDto>> SearchAsync(SearchUsersPayload payload, CancellationToken cancellationToken = default);
}
