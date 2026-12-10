using Krakenar.Core.Roles;

namespace Krakenar.Core.ApiKeys;

public interface IApiKeyRepository
{
  Task<ApiKey?> LoadAsync(ApiKeyId id, CancellationToken cancellationToken = default);
  Task<IReadOnlyCollection<ApiKey>> LoadAsync(IEnumerable<ApiKeyId> ids, CancellationToken cancellationToken = default);
  Task<IReadOnlyCollection<ApiKey>> LoadAsync(RoleId roleId, CancellationToken cancellationToken = default);

  Task AuthenticateAsync(ApiKey apiKey, CancellationToken cancellationToken = default);
  Task SaveAsync(ApiKey apiKey, CancellationToken cancellationToken = default);
  Task SaveAsync(IEnumerable<ApiKey> apiKeys, CancellationToken cancellationToken = default);
}
