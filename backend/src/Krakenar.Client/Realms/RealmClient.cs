using Krakenar.Client.Search;
using Krakenar.Contracts;
using Krakenar.Contracts.Realms;
using Krakenar.Contracts.Search;

namespace Krakenar.Client.Realms;

internal sealed class RealmClient : KrakenarClient, IRealmService
{
  private const string BasePath = "/api/realms";

  public RealmClient(HttpClient httpClient, KrakenarSettings settings) : base(httpClient, settings)
  {
  }

  public async Task<CreateOrReplaceRealmResult> CreateOrReplaceAsync(CreateOrReplaceRealmPayload payload, Guid? id, IRequestOptions? options)
  {
    ApiResult<RealmDto> result = id.HasValue
      ? await PutAsync<RealmDto>(GetPath(id), payload, options)
      : await PostAsync<RealmDto>(GetPath(), payload, options);
    return new CreateOrReplaceRealmResult(result.GetValue(), result.StatusCode == HttpStatusCode.Created);
  }

  public async Task<RealmDto> DeleteAsync(Guid id, IRequestOptions? options)
  {
    return (await DeleteAsync<RealmDto>(GetPath(id), options)).GetValue();
  }

  public async Task<RealmDto?> ReadAsync(Guid? id, string? uniqueSlug, IRequestOptions? options)
  {
    Dictionary<Guid, RealmDto> realms = new(capacity: 2);

    if (id.HasValue)
    {
      RealmDto? realm = (await GetAsync<RealmDto>(GetPath(id), options)).Value;
      if (realm is not null)
      {
        realms[realm.Id] = realm;
      }
    }

    if (!string.IsNullOrWhiteSpace(uniqueSlug))
    {
      RealmDto? realm = (await GetAsync<RealmDto>(new Uri($"{BasePath}/slug:{uniqueSlug}", UriKind.Relative), options)).Value;
      if (realm is not null)
      {
        realms[realm.Id] = realm;
      }
    }

    if (realms.Count > 1)
    {
      throw TooManyResultsException<RealmDto>.ExpectedSingle(realms.Count);
    }

    return realms.Values.SingleOrDefault();
  }

  public async Task<RealmDto> RotateSigningKeyAsync(Guid id, IRequestOptions? options)
  {
    return (await PostAsync<RealmDto>(new Uri($"{GetPath(id)}/signing-key/rotate", UriKind.Relative), payload: null, options)).GetValue();
  }

  public async Task<SearchResults<RealmDto>> SearchAsync(SearchRealmsPayload payload, IRequestOptions? options)
  {
    return (await GetAsync<SearchResults<RealmDto>>(new Uri($"{BasePath}?{payload.ToQueryParameters().ToQueryString()}", UriKind.Relative), options)).GetValue();
  }

  public async Task<RealmDto> UpdateAsync(Guid id, UpdateRealmPayload payload, IRequestOptions? options)
  {
    return (await PatchAsync<RealmDto>(GetPath(id), payload, options)).GetValue();
  }

  private static Uri GetPath(Guid? id = null) => new(id.HasValue ? $"{BasePath}/{id}" : BasePath, UriKind.Relative);
}
