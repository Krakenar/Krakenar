using Krakenar.Client;
using Krakenar.Contracts;
using Krakenar.Contracts.Tokens;

namespace Krakenar.Web;

[Trait(Traits.Category, Categories.EndToEnd)]
public class TokenE2ETests : E2ETests
{
  public TokenE2ETests() : base()
  {
  }

  [Theory(DisplayName = "CreateToken should return 400 Bad Request when a constrained field is invalid.")]
  [InlineData("lifetime")]
  [InlineData("algorithm")]
  [InlineData("audience")]
  [InlineData("issuer")]
  public async Task Given_InvalidCreateTokenPayload_When_Create_Then_BadRequest(string field)
  {
    CreateTokenPayload payload = field switch
    {
      "lifetime" => new() { LifetimeSeconds = 0 },
      "algorithm" => new() { Algorithm = "RS256" },
      "audience" => new() { Audience = new string('a', 2049) },
      "issuer" => new() { Issuer = new string('b', 2049) },
      _ => throw new ArgumentOutOfRangeException(nameof(field), field, "The field is not supported.")
    };

    ProblemDetails problemDetails = await PostAsync("/api/tokens", payload);
    AssertValidationFailures(problemDetails.Error!, field switch
    {
      "lifetime" => "LifetimeSeconds",
      "algorithm" => "Algorithm",
      "audience" => "Audience",
      "issuer" => "Issuer",
      _ => field
    });
  }

  [Fact(DisplayName = "ValidateToken should return 400 Bad Request when the token is too long.")]
  public async Task Given_TokenTooLong_When_Validate_Then_BadRequest()
  {
    ProblemDetails problemDetails = await PostAsync("/api/tokens/validate", new ValidateTokenPayload(new string('a', 8 * 1024 + 1)));
    AssertValidationFailures(problemDetails.Error!, "Token");
  }

  private async Task<ProblemDetails> PostAsync(string path, object payload)
  {
    Uri requestUri = new(path, UriKind.Relative);
    using HttpRequestMessage request = new(HttpMethod.Post, requestUri);
    Assert.NotNull(KrakenarSettings.Basic);
    request.Headers.Authorization = new AuthenticationHeaderValue(Schemes.Basic, KrakenarSettings.Basic.Encode());
    request.Content = JsonContent.Create(payload, mediaType: null, SerializerOptions);

    using HttpResponseMessage response = await HttpClient.SendAsync(request);
    Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

    string content = await response.Content.ReadAsStringAsync();
    ProblemDetails? problemDetails = JsonSerializer.Deserialize<ProblemDetails>(content, SerializerOptions);
    Assert.NotNull(problemDetails);
    Assert.Equal("https://tools.ietf.org/html/rfc9110#section-15.5.1", problemDetails.Type);
    Assert.Equal("Validation", problemDetails.Title);
    Assert.Equal((int)HttpStatusCode.BadRequest, problemDetails.Status);
    Assert.EndsWith(path, problemDetails.Instance);
    Assert.NotNull(problemDetails.Error);
    Assert.Equal("Validation", problemDetails.Error.Code);
    Assert.Equal("Validation failed.", problemDetails.Detail);
    Assert.Equal(problemDetails.Detail, problemDetails.Error.Message);
    return problemDetails;
  }
}
