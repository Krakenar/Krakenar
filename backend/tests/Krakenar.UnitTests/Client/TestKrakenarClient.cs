using Krakenar.Contracts;

namespace Krakenar.Client;

internal sealed class TestKrakenarClient : KrakenarClient
{
  public TestKrakenarClient(HttpClient httpClient, KrakenarSettings settings) : base(httpClient, settings)
  {
  }

  public HttpClient Client => HttpClient;
  public JsonSerializerOptions Options => SerializerOptions;

  public Task<ApiResult<T>> Delete<T>(Uri uri, IRequestOptions? options = null) => DeleteAsync<T>(uri, options);
  public Task<ApiResult<T>> Get<T>(Uri uri, IRequestOptions? options = null) => GetAsync<T>(uri, options);
  public Task<ApiResult<T>> Patch<T>(Uri uri, object? payload, IRequestOptions? options = null) => PatchAsync<T>(uri, payload, options);
  public Task<ApiResult<T>> Post<T>(Uri uri, object? payload, IRequestOptions? options = null) => PostAsync<T>(uri, payload, options);
  public Task<ApiResult<T>> Put<T>(Uri uri, object? payload, IRequestOptions? options = null) => PutAsync<T>(uri, payload, options);
}
