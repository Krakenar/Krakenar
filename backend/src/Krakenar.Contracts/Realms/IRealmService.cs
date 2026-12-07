namespace Krakenar.Contracts.Realms;

public interface IRealmService
{
  Task<CreateOrReplaceRealmResult> CreateOrReplaceAsync(CreateOrReplaceRealmPayload payload, Guid? id = null, IRequestOptions? options = null);
  Task<RealmDto?> ReadAsync(Guid? id = null, string? uniqueSlug = null, IRequestOptions? options = null);
}
