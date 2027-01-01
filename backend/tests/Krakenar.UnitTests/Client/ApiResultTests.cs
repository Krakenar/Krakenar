namespace Krakenar.Client;

[Trait(Traits.Category, Categories.Unit)]
public class ApiResultTests
{
  private readonly CancellationToken _cancellationToken;
  private readonly JsonSerializerOptions _serializerOptions = new()
  {
    PropertyNamingPolicy = JsonNamingPolicy.CamelCase
  };

  public ApiResultTests()
  {
    _cancellationToken = default;
  }

  [Fact(DisplayName = "CreateAsync: it should deserialize the value and copy response metadata on success.")]
  public async Task Given_SuccessJson_When_CreateAsync_Then_ValueAndMetadata()
  {
    Guid id = Guid.NewGuid();
    using HttpResponseMessage response = new(HttpStatusCode.OK)
    {
      ReasonPhrase = "  OK  ",
      Version = new Version(1, 1),
      Content = new StringContent($"  {{\"id\":\"{id}\",\"uniqueSlug\":\"acme\"}}  ", Encoding.UTF8, "application/json")
    };
    response.Headers.TryAddWithoutValidation("X-Request-Id", ["abc", "def"]);

    ApiResult<RealmPayload> result = await ApiResult.CreateAsync<RealmPayload>(response, _serializerOptions, _cancellationToken);

    Assert.Equal(HttpStatusCode.OK, result.StatusCode);
    Assert.True(result.IsSuccessStatusCode);
    Assert.Equal("OK", result.ReasonPhrase);
    Assert.Equal(new Version(1, 1), result.Version);
    Assert.Equal($"{{\"id\":\"{id}\",\"uniqueSlug\":\"acme\"}}", result.Content);
    Assert.Null(result.ProblemDetails);
    Assert.NotNull(result.Value);
    Assert.Equal(id, result.Value.Id);
    Assert.Equal("acme", result.Value.UniqueSlug);
    KeyValuePair<string, IReadOnlyCollection<string>> requestId = Assert.Single(
      result.Headers,
      header => header.Key.Equals("X-Request-Id", StringComparison.OrdinalIgnoreCase));
    Assert.Equal(["abc", "def"], requestId.Value);
    Assert.Empty(result.TrailingHeaders);
  }

  [Fact(DisplayName = "CreateAsync: it should deserialize ProblemDetails and leave Value default on failure.")]
  public async Task Given_ErrorProblemDetails_When_CreateAsync_Then_ProblemDetailsWithoutValue()
  {
    using HttpResponseMessage response = new(HttpStatusCode.NotFound)
    {
      Content = new StringContent(
        """
        {"type":"https://example.com/not-found","title":"Not Found","status":404,"detail":"Missing.","instance":"/api/realms/1","error":{"code":"RealmNotFound","message":"The specified realm was not found.","data":{"Realm":"acme"}}}
        """,
        Encoding.UTF8,
        "application/problem+json")
    };

    ApiResult<RealmPayload> result = await ApiResult.CreateAsync<RealmPayload>(response, _serializerOptions, _cancellationToken);

    Assert.Equal(HttpStatusCode.NotFound, result.StatusCode);
    Assert.False(result.IsSuccessStatusCode);
    Assert.Null(result.Value);
    Assert.NotNull(result.ProblemDetails);
    Assert.Equal("https://example.com/not-found", result.ProblemDetails.Type);
    Assert.Equal("Not Found", result.ProblemDetails.Title);
    Assert.Equal(404, result.ProblemDetails.Status);
    Assert.Equal("Missing.", result.ProblemDetails.Detail);
    Assert.Equal("/api/realms/1", result.ProblemDetails.Instance);
    Assert.NotNull(result.ProblemDetails.Error);
    Assert.Equal("RealmNotFound", result.ProblemDetails.Error.Code);
    Assert.Equal("The specified realm was not found.", result.ProblemDetails.Error.Message);
  }

  [Theory(DisplayName = "CreateAsync: it should keep Value and ProblemDetails default when the body is empty or white space.")]
  [InlineData(null)]
  [InlineData("")]
  [InlineData("   ")]
  public async Task Given_EmptyBody_When_CreateAsync_Then_DefaultPayloads(string? body)
  {
    using HttpResponseMessage success = new(HttpStatusCode.NoContent);
    using HttpResponseMessage failure = new(HttpStatusCode.BadRequest);
    if (body is not null)
    {
      success.Content = new StringContent(body, Encoding.UTF8, "application/json");
      failure.Content = new StringContent(body, Encoding.UTF8, "application/json");
    }

    ApiResult<RealmPayload> successResult = await ApiResult.CreateAsync<RealmPayload>(success, _serializerOptions, _cancellationToken);
    ApiResult<RealmPayload> failureResult = await ApiResult.CreateAsync<RealmPayload>(failure, _serializerOptions, _cancellationToken);

    Assert.Null(successResult.Value);
    Assert.Null(successResult.ProblemDetails);
    Assert.Null(failureResult.Value);
    Assert.Null(failureResult.ProblemDetails);
  }

  [Fact(DisplayName = "CreateAsync: it should swallow invalid JSON and content read failures.")]
  public async Task Given_InvalidOrUnreadableContent_When_CreateAsync_Then_DefaultPayloads()
  {
    using HttpResponseMessage invalidSuccess = new(HttpStatusCode.OK)
    {
      Content = new StringContent("{not-json", Encoding.UTF8, "application/json")
    };
    using HttpResponseMessage invalidFailure = new(HttpStatusCode.Conflict)
    {
      Content = new StringContent("{not-json", Encoding.UTF8, "application/json")
    };
    using HttpResponseMessage unreadable = new(HttpStatusCode.OK)
    {
      Content = new ThrowingHttpContent()
    };

    ApiResult<RealmPayload> invalidSuccessResult = await ApiResult.CreateAsync<RealmPayload>(invalidSuccess, _serializerOptions, _cancellationToken);
    ApiResult<RealmPayload> invalidFailureResult = await ApiResult.CreateAsync<RealmPayload>(invalidFailure, _serializerOptions, _cancellationToken);
    ApiResult<RealmPayload> unreadableResult = await ApiResult.CreateAsync<RealmPayload>(unreadable, _serializerOptions, _cancellationToken);

    Assert.Equal("{not-json", invalidSuccessResult.Content);
    Assert.Null(invalidSuccessResult.Value);
    Assert.Null(invalidFailureResult.ProblemDetails);
    Assert.Null(unreadableResult.Content);
    Assert.Null(unreadableResult.Value);
  }

  [Fact(DisplayName = "CreateAsync: it should deserialize with default serializer options when none are provided.")]
  public async Task Given_PascalCaseJson_When_CreateAsyncWithoutOptions_Then_Value()
  {
    using HttpResponseMessage response = new(HttpStatusCode.OK)
    {
      Content = new StringContent("""{"Id":"aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa","UniqueSlug":"acme"}""", Encoding.UTF8, "application/json")
    };

    ApiResult<RealmPayload> result = await ApiResult.CreateAsync<RealmPayload>(response, _cancellationToken);

    Assert.NotNull(result.Value);
    Assert.Equal(Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"), result.Value.Id);
    Assert.Equal("acme", result.Value.UniqueSlug);
  }

  [Fact(DisplayName = "GetValue: it should return the value when present and throw when it is missing.")]
  public void Given_ValueOrMissing_When_GetValue_Then_ReturnedOrInvalidOperationException()
  {
    RealmPayload payload = new() { Id = Guid.NewGuid(), UniqueSlug = "acme" };
    ApiResult<RealmPayload> withValue = CreateResult(payload);
    ApiResult<RealmPayload> withoutValue = CreateResult(value: null);

    Assert.Same(payload, withValue.GetValue());
    InvalidOperationException exception = Assert.Throws<InvalidOperationException>(withoutValue.GetValue);
    Assert.Equal("The API result does not contain a value.", exception.Message);
  }

  [Fact(DisplayName = "Constructor: it should clean blank reason and content, and snapshot headers as read-only copies.")]
  public void Given_BlankStringsAndMutableHeaders_When_Constructed_Then_CleanedAndSnapshotted()
  {
    Dictionary<string, IReadOnlyCollection<string>> headers = new()
    {
      ["X-Test"] = new List<string> { "one" }
    };
    Dictionary<string, IReadOnlyCollection<string>> trailingHeaders = new()
    {
      ["X-Trailer"] = new List<string> { "two" }
    };

    ApiResult<RealmPayload> result = new(
      HttpStatusCode.OK,
      isSuccessStatusCode: true,
      reasonPhrase: "   ",
      version: new Version(2, 0),
      content: "\t",
      problemDetails: null,
      value: null,
      headers,
      trailingHeaders);

    headers["X-Test"] = new List<string> { "mutated" };
    trailingHeaders.Clear();

    Assert.Null(result.ReasonPhrase);
    Assert.Null(result.Content);
    Assert.Equal(["one"], result.Headers["X-Test"]);
    Assert.Equal(["two"], result.TrailingHeaders["X-Trailer"]);
    Assert.Throws<NotSupportedException>(() => ((IDictionary<string, IReadOnlyCollection<string>>)result.Headers).Add("X-Other", ["x"]));
  }

  private static ApiResult<RealmPayload> CreateResult(RealmPayload? value) => new(
    HttpStatusCode.OK,
    isSuccessStatusCode: true,
    reasonPhrase: "OK",
    version: new Version(1, 1),
    content: null,
    problemDetails: null,
    value,
    headers: new Dictionary<string, IReadOnlyCollection<string>>(),
    trailingHeaders: new Dictionary<string, IReadOnlyCollection<string>>());

  private sealed class RealmPayload
  {
    public Guid Id { get; set; }
    public string? UniqueSlug { get; set; }
  }
}
