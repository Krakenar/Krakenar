using Krakenar.Web.Models.Errors;

namespace Krakenar.Web.Models.Errors;

[Trait(Traits.Category, Categories.Unit)]
public class TooManyRequestsErrorTests
{
  [Fact(DisplayName = "TooManyRequestsError: it should expose a generic code and message.")]
  public void Given_NewError_Then_GenericCodeAndMessage()
  {
    TooManyRequestsError error = new();

    Assert.Equal("TooManyRequests", error.Code);
    Assert.Equal("The request rate limit was exceeded.", error.Message);
    Assert.Empty(error.Data);
  }
}
