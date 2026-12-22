using System.Net;

namespace Krakenar.Client;

[Trait(Traits.Category, Categories.Unit)]
public class KrakenarClientExceptionTests
{
  [Fact(DisplayName = "Constructor: it should keep the API result and use the unexpected-client message.")]
  public void Given_Result_When_Constructed_Then_ResultAndMessage()
  {
    ApiResult result = new ApiResult<object>(
      HttpStatusCode.InternalServerError,
      isSuccessStatusCode: false,
      reasonPhrase: "Internal Server Error",
      version: new Version(1, 1),
      content: "boom",
      problemDetails: null,
      value: null,
      headers: new Dictionary<string, IReadOnlyCollection<string>>(),
      trailingHeaders: new Dictionary<string, IReadOnlyCollection<string>>());

    KrakenarClientException exception = new(result);

    Assert.Equal("An unexpected exception occurred from the Krakenar client.", exception.Message);
    Assert.Same(result, exception.Result);
    Assert.Same(result, exception.Data["Result"]);
  }
}
