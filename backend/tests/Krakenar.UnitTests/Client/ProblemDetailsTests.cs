using Krakenar.Contracts;

namespace Krakenar.Client;

[Trait(Traits.Category, Categories.Unit)]
public class ProblemDetailsTests
{
  private static readonly JsonSerializerOptions CamelCaseOptions = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };

  [Fact(DisplayName = "It should deserialize RFC problem details and the nested error using JSON property names.")]
  public void Given_Json_When_Deserialize_Then_Mapped()
  {
    const string json = """
      {"type":"about:blank","title":"Conflict","status":409,"detail":"Already used.","instance":"/api/realms","error":{"code":"UniqueSlugAlreadyUsed","message":"Used.","data":{"UniqueSlug":"acme"}}}
      """;

    ProblemDetails? details = JsonSerializer.Deserialize<ProblemDetails>(json, CamelCaseOptions);

    Assert.NotNull(details);
    Assert.Equal("about:blank", details.Type);
    Assert.Equal("Conflict", details.Title);
    Assert.Equal(409, details.Status);
    Assert.Equal("Already used.", details.Detail);
    Assert.Equal("/api/realms", details.Instance);
    Assert.NotNull(details.Error);
    Assert.Equal("UniqueSlugAlreadyUsed", details.Error.Code);
    Assert.Equal("Used.", details.Error.Message);
  }

  [Fact(DisplayName = "It should leave every member null when the JSON object is empty.")]
  public void Given_EmptyObject_When_Deserialize_Then_NullMembers()
  {
    ProblemDetails? details = JsonSerializer.Deserialize<ProblemDetails>("{}");

    Assert.NotNull(details);
    Assert.Null(details.Type);
    Assert.Null(details.Title);
    Assert.Null(details.Status);
    Assert.Null(details.Detail);
    Assert.Null(details.Instance);
    Assert.Null(details.Error);
  }
}
