using Krakenar.Web.Models.Errors;

namespace Krakenar.Web.Models.Errors;

[Trait(Traits.Category, Categories.Unit)]
public class InternalServerErrorTests
{
  [Fact(DisplayName = "InternalServerError: it should expose a generic code and message.")]
  public void Given_NewError_Then_GenericCodeAndMessage()
  {
    InternalServerError error = new();

    Assert.Equal("InternalServerError", error.Code);
    Assert.Equal("An unexpected error occurred.", error.Message);
    Assert.Empty(error.Data);
  }
}
