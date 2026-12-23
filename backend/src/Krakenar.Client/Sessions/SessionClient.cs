using Krakenar.Client.Search;
using Krakenar.Contracts;
using Krakenar.Contracts.Search;
using Krakenar.Contracts.Sessions;

namespace Krakenar.Client.Sessions;

internal sealed class SessionClient : KrakenarClient, ISessionService
{
  private const string BasePath = "/api/sessions";

  public SessionClient(HttpClient httpClient, KrakenarSettings settings) : base(httpClient, settings)
  {
  }

  public async Task<SessionDto> CreateAsync(CreateSessionPayload payload, IRequestOptions? options)
  {
    return (await PostAsync<SessionDto>(GetPath(), payload, options)).GetValue();
  }

  public async Task<SessionDto?> ReadAsync(Guid id, IRequestOptions? options)
  {
    return (await GetAsync<SessionDto>(GetPath(id), options)).Value;
  }

  public async Task<SessionDto> RenewAsync(RenewSessionPayload payload, IRequestOptions? options)
  {
    return (await PostAsync<SessionDto>(new Uri($"{BasePath}/renew", UriKind.Relative), payload, options)).GetValue();
  }

  public async Task<SearchResults<SessionDto>> SearchAsync(SearchSessionsPayload payload, IRequestOptions? options)
  {
    Dictionary<string, List<object?>> parameters = payload.ToQueryParameters();
    if (payload.UserId.HasValue)
    {
      parameters["user"] = [payload.UserId.Value];
    }
    if (payload.IsPersistent.HasValue)
    {
      parameters["persistent"] = [payload.IsPersistent.Value];
    }
    if (payload.IsActive.HasValue)
    {
      parameters["active"] = [payload.IsActive.Value];
    }
    return (await GetAsync<SearchResults<SessionDto>>(new Uri($"{BasePath}?{parameters.ToQueryString()}", UriKind.Relative), options)).GetValue();
  }

  public async Task<SessionDto> SignInAsync(SignInSessionPayload payload, IRequestOptions? options)
  {
    return (await PostAsync<SessionDto>(new Uri($"{BasePath}/sign/in", UriKind.Relative), payload, options)).GetValue();
  }

  public async Task<SessionDto> SignOutAsync(Guid id, IRequestOptions? options)
  {
    return (await PostAsync<SessionDto>(new Uri($"{GetPath(id)}/sign/out", UriKind.Relative), payload: null, options)).GetValue();
  }

  private static Uri GetPath(Guid? id = null) => new(id.HasValue ? $"{BasePath}/{id}" : BasePath, UriKind.Relative);
}
