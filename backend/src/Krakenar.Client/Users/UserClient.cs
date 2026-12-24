using Krakenar.Client.Search;
using Krakenar.Contracts;
using Krakenar.Contracts.Search;
using Krakenar.Contracts.Users;

namespace Krakenar.Client.Users;

internal sealed class UserClient : KrakenarClient, IUserService
{
  private const string BasePath = "/api/users";

  public UserClient(HttpClient httpClient, KrakenarSettings settings) : base(httpClient, settings)
  {
  }

  public async Task<UserDto> AssignRoleAsync(Guid id, string role, IRequestOptions? options)
  {
    return (await PutAsync<UserDto>(new Uri($"{GetPath(id)}/roles/{role}", UriKind.Relative), payload: null, options)).GetValue();
  }

  public async Task<UserDto> AuthenticateAsync(AuthenticateUserPayload payload, IRequestOptions? options)
  {
    return (await PostAsync<UserDto>(new Uri($"{BasePath}/authenticate", UriKind.Relative), payload, options)).GetValue();
  }

  public async Task<UserDto> ChangePasswordAsync(Guid id, ChangeUserPasswordPayload payload, IRequestOptions? options)
  {
    return (await PostAsync<UserDto>(new Uri($"{GetPath(id)}/password/change", UriKind.Relative), payload, options)).GetValue();
  }

  public async Task<CreateOrReplaceUserResult> CreateOrReplaceAsync(CreateOrReplaceUserPayload payload, Guid? id, IRequestOptions? options)
  {
    ApiResult<UserDto> result = id.HasValue
      ? await PutAsync<UserDto>(GetPath(id), payload, options)
      : await PostAsync<UserDto>(GetPath(), payload, options);
    return new CreateOrReplaceUserResult(result.GetValue(), result.StatusCode == HttpStatusCode.Created);
  }

  public async Task<UserDto> DeleteAsync(Guid id, IRequestOptions? options)
  {
    return (await DeleteAsync<UserDto>(GetPath(id), options)).GetValue();
  }

  public async Task<UserDto> DisableAsync(Guid id, IRequestOptions? options)
  {
    return (await PostAsync<UserDto>(new Uri($"{GetPath(id)}/disable", UriKind.Relative), payload: null, options)).GetValue();
  }

  public async Task<UserDto> EnableAsync(Guid id, IRequestOptions? options)
  {
    return (await PostAsync<UserDto>(new Uri($"{GetPath(id)}/enable", UriKind.Relative), payload: null, options)).GetValue();
  }

  public async Task<UserDto?> ReadAsync(Guid? id, string? uniqueName, CustomIdentifierDto? customIdentifier, IRequestOptions? options)
  {
    Dictionary<Guid, UserDto> users = new(capacity: 3);

    if (id.HasValue)
    {
      UserDto? user = (await GetAsync<UserDto>(GetPath(id), options)).Value;
      if (user is not null)
      {
        users[user.Id] = user;
      }
    }

    if (!string.IsNullOrWhiteSpace(uniqueName))
    {
      UserDto? user = (await GetAsync<UserDto>(new Uri($"{BasePath}/name:{uniqueName}", UriKind.Relative), options)).Value;
      if (user is not null)
      {
        users[user.Id] = user;
      }
    }

    if (customIdentifier is not null)
    {
      UserDto? user = (await GetAsync<UserDto>(new Uri($"{BasePath}/identifier/key:{customIdentifier.Key}/value:{customIdentifier.Value}", UriKind.Relative), options)).Value;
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

  public async Task<UserDto> RemoveIdentifierAsync(Guid id, string key, IRequestOptions? options)
  {
    return (await DeleteAsync<UserDto>(new Uri($"{GetPath(id)}/identifiers/key:{key}", UriKind.Relative), options)).GetValue();
  }

  public async Task<UserDto> ResetPasswordAsync(Guid id, ResetUserPasswordPayload payload, IRequestOptions? options)
  {
    return (await PostAsync<UserDto>(new Uri($"{GetPath(id)}/password/reset", UriKind.Relative), payload, options)).GetValue();
  }

  public async Task<UserDto> SaveIdentifierAsync(Guid id, string key, SaveUserIdentifierPayload payload, IRequestOptions? options)
  {
    return (await PutAsync<UserDto>(new Uri($"{GetPath(id)}/identifiers/key:{key}", UriKind.Relative), payload, options)).GetValue();
  }

  public async Task<SearchResults<UserDto>> SearchAsync(SearchUsersPayload payload, IRequestOptions? options)
  {
    Dictionary<string, List<object?>> parameters = payload.ToQueryParameters();
    if (payload.HasPassword.HasValue)
    {
      parameters["password"] = [payload.HasPassword.Value];
    }
    if (payload.IsDisabled.HasValue)
    {
      parameters["disabled"] = [payload.IsDisabled.Value];
    }
    if (payload.IsConfirmed.HasValue)
    {
      parameters["confirmed"] = [payload.IsConfirmed.Value];
    }
    if (payload.HasAuthenticated.HasValue)
    {
      parameters["authenticated"] = [payload.HasAuthenticated.Value];
    }
    if (payload.RoleId.HasValue)
    {
      parameters["role"] = [payload.RoleId.Value];
    }
    return (await GetAsync<SearchResults<UserDto>>(new Uri($"{BasePath}?{parameters.ToQueryString()}", UriKind.Relative), options)).GetValue();
  }

  public async Task<UserDto> SignOutAsync(Guid id, IRequestOptions? options)
  {
    return (await PostAsync<UserDto>(new Uri($"{GetPath(id)}/sign/out", UriKind.Relative), payload: null, options)).GetValue();
  }

  public async Task<UserDto> UnassignAsync(Guid id, string role, IRequestOptions? options)
  {
    return (await DeleteAsync<UserDto>(new Uri($"{GetPath(id)}/roles/{role}", UriKind.Relative), options)).GetValue();
  }

  public async Task<UserDto> UpdateAsync(Guid id, UpdateUserPayload payload, IRequestOptions? options)
  {
    return (await PatchAsync<UserDto>(GetPath(id), payload, options)).GetValue();
  }

  private static Uri GetPath(Guid? id = null) => new(id.HasValue ? $"{BasePath}/{id}" : BasePath, UriKind.Relative);
}
