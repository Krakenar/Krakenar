using FluentValidation;
using Krakenar.Client.Validators;
using Krakenar.Contracts;

namespace Krakenar.Client;

internal abstract class KrakenarClient
{
  protected virtual HttpClient HttpClient { get; }
  protected virtual JsonSerializerOptions SerializerOptions { get; } = new();

  protected KrakenarClient(HttpClient httpClient, KrakenarSettings settings)
  {
    HttpClient = httpClient;
    HttpClient.Apply(settings);

    SerializerOptions.Converters.Add(new JsonStringEnumConverter());
    SerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
  }

  protected virtual Task<ApiResult<T>> DeleteAsync<T>(Uri uri, IRequestOptions? options)
    => SendAsync<T>(HttpMethod.Delete, uri, options);

  protected virtual Task<ApiResult<T>> GetAsync<T>(Uri uri, IRequestOptions? options)
    => SendAsync<T>(HttpMethod.Get, uri, options);

  protected virtual Task<ApiResult<T>> PatchAsync<T>(Uri uri, object? payload, IRequestOptions? options)
    => SendAsync<T>(HttpMethod.Patch, uri, payload, options);

  protected virtual Task<ApiResult<T>> PostAsync<T>(Uri uri, object? payload, IRequestOptions? options)
    => SendAsync<T>(HttpMethod.Post, uri, payload, options);

  protected virtual Task<ApiResult<T>> PutAsync<T>(Uri uri, object? payload, IRequestOptions? options)
    => SendAsync<T>(HttpMethod.Put, uri, payload, options);

  protected virtual Task<ApiResult<T>> SendAsync<T>(HttpMethod method, Uri uri, IRequestOptions? options)
    => SendAsync<T>(method, uri, payload: null, options);
  protected virtual async Task<ApiResult<T>> SendAsync<T>(HttpMethod method, Uri uri, object? payload, IRequestOptions? options)
  {
    options ??= new RequestOptions();
    new RequestOptionsValidator().ValidateAndThrow(options);

    using HttpRequestMessage request = new(method, uri);
    if (payload is not null)
    {
      request.Content = JsonContent.Create(payload, payload.GetType(), mediaType: null, SerializerOptions);
    }
    request.Apply(options);

    using HttpResponseMessage response = await HttpClient.SendAsync(request, options.CancellationToken);

    ApiResult<T> result = await ApiResult<T>.CreateAsync(response, SerializerOptions, options.CancellationToken);
    if (!result.IsSuccessStatusCode)
    {
      if (response.StatusCode != HttpStatusCode.NotFound || (result.ProblemDetails is not null && result.ProblemDetails.Error is not null))
      {
        throw new KrakenarClientException(result);
      }
    }

    return result;
  }
}
