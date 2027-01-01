using Logitar;

namespace Krakenar.Client;

public abstract record ApiResult
{
  public HttpStatusCode StatusCode { get; }
  public bool IsSuccessStatusCode { get; }
  public string? ReasonPhrase { get; }
  public Version Version { get; } = new();

  public string? Content { get; }
  public ProblemDetails? ProblemDetails { get; }

  public IReadOnlyDictionary<string, IReadOnlyCollection<string>> Headers { get; }
  public IReadOnlyDictionary<string, IReadOnlyCollection<string>> TrailingHeaders { get; }

  public ApiResult(
    HttpStatusCode statusCode,
    bool isSuccessStatusCode,
    string? reasonPhrase,
    Version version,
    string? content,
    ProblemDetails? problemDetails,
    IReadOnlyDictionary<string, IReadOnlyCollection<string>> headers,
    IReadOnlyDictionary<string, IReadOnlyCollection<string>> trailingHeaders)
  {
    StatusCode = statusCode;
    IsSuccessStatusCode = isSuccessStatusCode;
    ReasonPhrase = reasonPhrase?.CleanTrim();
    Version = version;

    Content = content?.CleanTrim();
    ProblemDetails = problemDetails;

    Headers = headers.ToDictionary(x => x.Key, x => (IReadOnlyCollection<string>)x.Value.ToList().AsReadOnly()).AsReadOnly();
    TrailingHeaders = trailingHeaders.ToDictionary(x => x.Key, x => (IReadOnlyCollection<string>)x.Value.ToList().AsReadOnly()).AsReadOnly();
  }

  public static Task<ApiResult<T>> CreateAsync<T>(HttpResponseMessage response, CancellationToken cancellationToken)
    => CreateAsync<T>(response, serializerOptions: null, cancellationToken);
  public static async Task<ApiResult<T>> CreateAsync<T>(HttpResponseMessage response, JsonSerializerOptions? serializerOptions, CancellationToken cancellationToken)
  {
    string? content = null;
    try
    {
      content = await response.Content.ReadAsStringAsync(cancellationToken);
    }
    catch (Exception)
    {
    }

    T? value = response.IsSuccessStatusCode ? TryDeserialize<T>(content, serializerOptions) : default;
    ProblemDetails? problemDetails = response.IsSuccessStatusCode ? null : TryDeserialize<ProblemDetails>(content, serializerOptions);

    Dictionary<string, IReadOnlyCollection<string>> headers = [];
    foreach (KeyValuePair<string, IEnumerable<string>> header in response.Headers)
    {
      headers[header.Key] = header.Value.ToList().AsReadOnly();
    }

    Dictionary<string, IReadOnlyCollection<string>> trailingHeaders = [];
    foreach (KeyValuePair<string, IEnumerable<string>> trailingHeader in response.TrailingHeaders)
    {
      trailingHeaders[trailingHeader.Key] = trailingHeader.Value.ToList().AsReadOnly();
    }

    return new ApiResult<T>(
      response.StatusCode,
      response.IsSuccessStatusCode,
      response.ReasonPhrase,
      response.Version,
      content,
      problemDetails,
      value,
      headers,
      trailingHeaders);
  }

  private static TValue? TryDeserialize<TValue>(string? value, JsonSerializerOptions? serializerOptions)
  {
    if (!string.IsNullOrWhiteSpace(value))
    {
      try
      {
        return JsonSerializer.Deserialize<TValue>(value, serializerOptions);
      }
      catch (Exception)
      {
      }
    }

    return default;
  }
}

public sealed record ApiResult<T> : ApiResult
{
  public T? Value { get; }

  public ApiResult(
    HttpStatusCode statusCode,
    bool isSuccessStatusCode,
    string? reasonPhrase,
    Version version,
    string? content,
    ProblemDetails? problemDetails,
    T? value,
    IReadOnlyDictionary<string, IReadOnlyCollection<string>> headers,
    IReadOnlyDictionary<string, IReadOnlyCollection<string>> trailingHeaders)
    : base(statusCode, isSuccessStatusCode, reasonPhrase, version, content, problemDetails, headers, trailingHeaders)
  {
    Value = value;
  }

  public T GetValue() => Value ?? throw new InvalidOperationException("The API result does not contain a value.");
}
