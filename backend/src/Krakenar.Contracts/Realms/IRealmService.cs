using Krakenar.Contracts.Search;

namespace Krakenar.Contracts.Realms;

public interface IRealmService
{
  Task<CreateOrReplaceRealmResult> CreateOrReplaceAsync(CreateOrReplaceRealmPayload payload, Guid? id = null, IRequestOptions? options = null);
  Task<RealmDto> DeleteAsync(Guid id, IRequestOptions? options = null);
  Task<RealmDto?> ReadAsync(Guid? id = null, string? uniqueSlug = null, IRequestOptions? options = null);
  Task<RealmDto> RotateSigningKeyAsync(Guid id, IRequestOptions? options = null);
  Task<SearchResults<RealmDto>> SearchAsync(SearchRealmsPayload payload, IRequestOptions? options = null);
  Task<RealmDto> UpdateAsync(Guid id, UpdateRealmPayload payload, IRequestOptions? options = null);
}
