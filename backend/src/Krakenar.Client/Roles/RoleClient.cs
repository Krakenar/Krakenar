using Krakenar.Client.Search;
using Krakenar.Contracts;
using Krakenar.Contracts.Roles;
using Krakenar.Contracts.Search;

namespace Krakenar.Client.Roles;

internal sealed class RoleClient : KrakenarClient, IRoleService
{
  private const string BasePath = "/api/roles";

  public RoleClient(HttpClient httpClient, KrakenarSettings settings) : base(httpClient, settings)
  {
  }

  public async Task<CreateOrReplaceRoleResult> CreateOrReplaceAsync(CreateOrReplaceRolePayload payload, Guid? id, IRequestOptions? options)
  {
    ApiResult<RoleDto> result = id.HasValue
      ? await PutAsync<RoleDto>(GetPath(id), payload, options)
      : await PostAsync<RoleDto>(GetPath(), payload, options);
    return new CreateOrReplaceRoleResult(result.GetValue(), result.StatusCode == HttpStatusCode.Created);
  }

  public async Task<RoleDto> DeleteAsync(Guid id, IRequestOptions? options)
  {
    return (await DeleteAsync<RoleDto>(GetPath(id), options)).GetValue();
  }

  public async Task<RoleDto?> ReadAsync(Guid? id, string? uniqueName, IRequestOptions? options)
  {
    Dictionary<Guid, RoleDto> roles = new(capacity: 2);

    if (id.HasValue)
    {
      RoleDto? role = (await GetAsync<RoleDto>(GetPath(id), options)).Value;
      if (role is not null)
      {
        roles[role.Id] = role;
      }
    }

    if (!string.IsNullOrWhiteSpace(uniqueName))
    {
      RoleDto? role = (await GetAsync<RoleDto>(new Uri($"{BasePath}/name:{uniqueName}", UriKind.Relative), options)).Value;
      if (role is not null)
      {
        roles[role.Id] = role;
      }
    }

    if (roles.Count > 1)
    {
      throw TooManyResultsException<RoleDto>.ExpectedSingle(roles.Count);
    }

    return roles.Values.SingleOrDefault();
  }

  public async Task<SearchResults<RoleDto>> SearchAsync(SearchRolesPayload payload, IRequestOptions? options)
  {
    return (await GetAsync<SearchResults<RoleDto>>(new Uri($"{BasePath}?{payload.ToQueryParameters().ToQueryString()}", UriKind.Relative), options)).GetValue();
  }

  public async Task<RoleDto> UpdateAsync(Guid id, UpdateRolePayload payload, IRequestOptions? options)
  {
    return (await PatchAsync<RoleDto>(GetPath(id), payload, options)).GetValue();
  }

  private static Uri GetPath(Guid? id = null) => new(id.HasValue ? $"{BasePath}/{id}" : BasePath, UriKind.Relative);
}
