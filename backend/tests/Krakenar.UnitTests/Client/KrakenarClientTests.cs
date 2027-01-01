using FluentValidation;
using Krakenar.Contracts;

namespace Krakenar.Client;

[Trait(Traits.Category, Categories.Unit)]
public class KrakenarClientTests : IDisposable
{
  private readonly StubHttpMessageHandler _handler = new();
  private readonly HttpClient _httpClient;
  private readonly TestKrakenarClient _client;

  public KrakenarClientTests()
  {
    _httpClient = new HttpClient(_handler)
    {
      BaseAddress = new Uri("https://krakenar.test")
    };
    _client = new TestKrakenarClient(_httpClient, new KrakenarSettings { ApiKey = "settings-key" });
  }

  [Fact(DisplayName = "Constructor: it should apply settings and configure camel-case enum serialization.")]
  public void Given_Settings_When_Constructed_Then_ClientAndSerializerConfigured()
  {
    Assert.Same(_httpClient, _client.Client);
    Assert.Equal(Schemes.Bearer, _httpClient.DefaultRequestHeaders.Authorization?.Scheme);
    Assert.Equal("settings-key", _httpClient.DefaultRequestHeaders.Authorization?.Parameter);
    Assert.Equal(JsonNamingPolicy.CamelCase, _client.Options.PropertyNamingPolicy);
    Assert.Contains(_client.Options.Converters, converter => converter is JsonStringEnumConverter);
  }

  [Theory(DisplayName = "It should send GET, DELETE, POST, PUT and PATCH with the expected method.")]
  [InlineData("GET")]
  [InlineData("DELETE")]
  [InlineData("POST")]
  [InlineData("PUT")]
  [InlineData("PATCH")]
  public async Task Given_Method_When_Send_Then_RequestUsesMethod(string method)
  {
    _handler.Handler = (_, _) => JsonResponse(HttpStatusCode.OK, """{"id":"aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"}""");
    Uri uri = new("/api/realms", UriKind.Relative);
    Payload payload = new() { UniqueSlug = "acme" };

    ApiResult<Payload> result = method switch
    {
      "GET" => await _client.Get<Payload>(uri),
      "DELETE" => await _client.Delete<Payload>(uri),
      "POST" => await _client.Post<Payload>(uri, payload),
      "PUT" => await _client.Put<Payload>(uri, payload),
      _ => await _client.Patch<Payload>(uri, payload)
    };

    Assert.NotNull(_handler.LastRequest);
    Assert.Equal(method, _handler.LastRequest.Method.Method);
    Assert.Equal(new Uri("https://krakenar.test/api/realms"), _handler.LastRequest.RequestUri);
    Assert.True(result.IsSuccessStatusCode);
    Assert.Equal(Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"), result.Value?.Id);
    if (method is "POST" or "PUT" or "PATCH")
    {
      Assert.Contains("\"uniqueSlug\":\"acme\"", _handler.LastRequestBody);
    }
    else
    {
      Assert.Null(_handler.LastRequestBody);
    }
  }

  [Fact(DisplayName = "SendAsync: it should apply request options and forward the cancellation token.")]
  public async Task Given_Options_When_Get_Then_HeadersAndTokenApplied()
  {
    using CancellationTokenSource cts = new();
    RequestOptions options = new(cts.Token)
    {
      Bearer = "  token  ",
      Realm = "  acme  ",
      Subject = "  admin  "
    };
    _handler.Handler = (_, _) => JsonResponse(HttpStatusCode.OK, """{"id":"aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"}""");

    await _client.Get<Payload>(new Uri("/api/realms/1", UriKind.Relative), options);

    Assert.NotNull(_handler.LastRequest);
    Assert.Equal(Schemes.Bearer, _handler.LastRequest.Headers.Authorization?.Scheme);
    Assert.Equal("token", _handler.LastRequest.Headers.Authorization?.Parameter);
    Assert.Equal("acme", Assert.Single(_handler.LastRequest.Headers.GetValues(Headers.Realm)));
    Assert.Equal("admin", Assert.Single(_handler.LastRequest.Headers.GetValues(Headers.Subject)));
    Assert.True(_handler.LastCancellationToken.CanBeCanceled);
  }

  [Fact(DisplayName = "SendAsync: it should use empty request options when none are provided.")]
  public async Task Given_NullOptions_When_Get_Then_DefaultOptionsUsed()
  {
    _handler.Handler = (_, _) => JsonResponse(HttpStatusCode.OK, """{"id":"aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"}""");

    await _client.Get<Payload>(new Uri("/api/realms/1", UriKind.Relative), options: null);

    Assert.NotNull(_handler.LastRequest);
    Assert.False(_handler.LastRequest.Headers.Contains(Headers.Realm));
  }

  [Fact(DisplayName = "SendAsync: it should return the result when a query responds 404 without an error.")]
  public async Task Given_NotFoundWithoutError_When_Get_Then_ResultReturned()
  {
    _handler.Handler = (_, _) => new HttpResponseMessage(HttpStatusCode.NotFound)
    {
      Content = new StringContent("""{"title":"Not Found","status":404}""", Encoding.UTF8, "application/problem+json")
    };

    ApiResult<Payload> result = await _client.Get<Payload>(new Uri("/api/realms/1", UriKind.Relative));

    Assert.Equal(HttpStatusCode.NotFound, result.StatusCode);
    Assert.Null(result.Value);
    Assert.NotNull(result.ProblemDetails);
    Assert.Null(result.ProblemDetails.Error);
  }

  [Fact(DisplayName = "SendAsync: it should return the result when a 404 has an empty body.")]
  public async Task Given_NotFoundWithoutBody_When_Get_Then_ResultReturned()
  {
    _handler.Handler = (_, _) => new HttpResponseMessage(HttpStatusCode.NotFound);

    ApiResult<Payload> result = await _client.Get<Payload>(new Uri("/api/realms/1", UriKind.Relative));

    Assert.Equal(HttpStatusCode.NotFound, result.StatusCode);
    Assert.Null(result.Value);
    Assert.Null(result.ProblemDetails);
  }

  [Fact(DisplayName = "SendAsync: it should throw KrakenarClientException when a 404 contains an error.")]
  public async Task Given_NotFoundWithError_When_Get_Then_KrakenarClientException()
  {
    _handler.Handler = (_, _) => new HttpResponseMessage(HttpStatusCode.NotFound)
    {
      Content = new StringContent(
        """{"title":"Not Found","status":404,"error":{"code":"RealmNotFound","message":"The specified realm was not found."}}""",
        Encoding.UTF8,
        "application/problem+json")
    };

    KrakenarClientException exception = await Assert.ThrowsAsync<KrakenarClientException>(
      () => _client.Get<Payload>(new Uri("/api/realms/1", UriKind.Relative)));

    Assert.Equal(HttpStatusCode.NotFound, exception.Result.StatusCode);
    Assert.Equal("RealmNotFound", exception.Result.ProblemDetails?.Error?.Code);
  }

  [Theory(DisplayName = "SendAsync: it should throw KrakenarClientException for non-success statuses other than a bare 404.")]
  [InlineData(HttpStatusCode.BadRequest)]
  [InlineData(HttpStatusCode.Unauthorized)]
  [InlineData(HttpStatusCode.Forbidden)]
  [InlineData(HttpStatusCode.Conflict)]
  [InlineData(HttpStatusCode.InternalServerError)]
  public async Task Given_ErrorStatus_When_Get_Then_KrakenarClientException(HttpStatusCode statusCode)
  {
    _handler.Handler = (_, _) => new HttpResponseMessage(statusCode)
    {
      Content = new StringContent("""{"title":"Error"}""", Encoding.UTF8, "application/problem+json")
    };

    KrakenarClientException exception = await Assert.ThrowsAsync<KrakenarClientException>(
      () => _client.Get<Payload>(new Uri("/api/realms/1", UriKind.Relative)));

    Assert.Equal(statusCode, exception.Result.StatusCode);
  }

  [Fact(DisplayName = "SendAsync: it should reject invalid request options before sending.")]
  public async Task Given_InvalidOptions_When_Get_Then_ValidationException()
  {
    RequestOptions options = new()
    {
      ApiKey = "key",
      Bearer = "token"
    };

    ValidationException exception = await Assert.ThrowsAsync<ValidationException>(
      () => _client.Get<Payload>(new Uri("/api/realms/1", UriKind.Relative), options));

    Assert.Contains(exception.Errors, error => error.ErrorCode == "AuthenticationMethodValidator");
    Assert.Null(_handler.LastRequest);
  }

  [Fact(DisplayName = "SendAsync: it should honor a cancelled token.")]
  public async Task Given_CancelledToken_When_Get_Then_OperationCanceledException()
  {
    using CancellationTokenSource cts = new();
    await cts.CancelAsync();

    await Assert.ThrowsAnyAsync<OperationCanceledException>(
      () => _client.Get<Payload>(new Uri("/api/realms/1", UriKind.Relative), new RequestOptions(cts.Token)));
  }

  public void Dispose()
  {
    _httpClient.Dispose();
    _handler.Dispose();
    GC.SuppressFinalize(this);
  }

  private static HttpResponseMessage JsonResponse(HttpStatusCode statusCode, string json) => new(statusCode)
  {
    Content = new StringContent(json, Encoding.UTF8, "application/json")
  };

  private sealed class Payload
  {
    public Guid Id { get; set; }
    public string? UniqueSlug { get; set; }
  }
}
