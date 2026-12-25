using Krakenar.Client;
using Krakenar.Contracts;

namespace Krakenar.Web;

[Trait(Traits.Category, Categories.EndToEnd)]
public class ResolveSubjectE2ETests : E2ETests
{
  public ResolveSubjectE2ETests() : base()
  {
  }

  [Fact(DisplayName = "Invalid X-Subject header should return 400 Bad Request.")]
  public async Task Given_InvalidSubjectHeader_When_ReadConfiguration_Then_BadRequest()
  {
    using HttpResponseMessage response = await SendAsync("   ");
    Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

    ProblemDetails problemDetails = await ReadProblemDetailsAsync(response);
    Assert.Equal("https://tools.ietf.org/html/rfc9110#section-15.5.1", problemDetails.Type);
    Assert.Equal("Validation", problemDetails.Title);
    Assert.Equal((int)HttpStatusCode.BadRequest, problemDetails.Status);
    Assert.EndsWith("/api/configuration", problemDetails.Instance);
    Assert.Contains("The subject header value is not valid.", problemDetails.Detail);

    Assert.NotNull(problemDetails.Error);
    Assert.Equal("Validation", problemDetails.Error.Code);
    Assert.Equal(problemDetails.Detail, problemDetails.Error.Message);
  }

  [Fact(DisplayName = "Unknown X-Subject header should return 404 Not Found.")]
  public async Task Given_UnknownSubjectHeader_When_ReadConfiguration_Then_NotFound()
  {
    string subject = Guid.NewGuid().ToString();
    using HttpResponseMessage response = await SendAsync(subject);
    Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);

    ProblemDetails problemDetails = await ReadProblemDetailsAsync(response);
    Assert.Equal("https://tools.ietf.org/html/rfc9110#section-15.5.5", problemDetails.Type);
    Assert.Equal("Entity Not Found", problemDetails.Title);
    Assert.Equal((int)HttpStatusCode.NotFound, problemDetails.Status);
    Assert.Equal("The specified entity was not found.", problemDetails.Detail);
    Assert.EndsWith("/api/configuration", problemDetails.Instance);

    Assert.NotNull(problemDetails.Error);
    Assert.Equal("EntityNotFound", problemDetails.Error.Code);
    Assert.Equal(problemDetails.Detail, problemDetails.Error.Message);
    Assert.Equal("User", GetDataString(problemDetails.Error, "EntityType"));
    Assert.Equal(subject, GetDataString(problemDetails.Error, "AttemptedValue"));
    Assert.Equal(Headers.Subject, GetDataString(problemDetails.Error, "PropertyName"));
  }

  private async Task<HttpResponseMessage> SendAsync(string subject)
  {
    Assert.NotNull(KrakenarSettings.Basic);

    Uri requestUri = new("/api/configuration", UriKind.Relative);
    using HttpRequestMessage request = new(HttpMethod.Get, requestUri);
    request.Headers.Authorization = new AuthenticationHeaderValue(Schemes.Basic, KrakenarSettings.Basic.Encode());
    Assert.True(request.Headers.TryAddWithoutValidation(Headers.Subject, subject));
    return await HttpClient.SendAsync(request);
  }

  private async Task<ProblemDetails> ReadProblemDetailsAsync(HttpResponseMessage response)
  {
    string content = await response.Content.ReadAsStringAsync();
    ProblemDetails? problemDetails = JsonSerializer.Deserialize<ProblemDetails>(content, SerializerOptions);
    Assert.NotNull(problemDetails);
    return problemDetails;
  }

  private static string? GetDataString(ErrorDto error, string key)
  {
    if (!error.Data.TryGetValue(key, out object? value) || value is null)
    {
      return null;
    }
    if (value is JsonElement element)
    {
      return element.ValueKind == JsonValueKind.String ? element.GetString() : element.ToString();
    }
    return value.ToString();
  }
}
