using FluentValidation.Results;
using Krakenar.Web.Models.Errors;

namespace Krakenar.Web.Models.Errors;

[Trait(Traits.Category, Categories.Unit)]
public class ValidationErrorTests
{
  [Fact(DisplayName = "ValidationError: it should keep the failures in data.")]
  public void Given_Failures_When_Constructed_Then_FailuresStored()
  {
    ValidationFailure failure = new("UniqueName", "The unique name is not valid.");

    ValidationError error = new([failure]);

    Assert.Equal("Validation", error.Code);
    Assert.Equal("Validation failed.", error.Message);
    IEnumerable<ValidationFailure> failures = Assert.IsAssignableFrom<IEnumerable<ValidationFailure>>(error.Data["Failures"]);
    Assert.Same(failure, Assert.Single(failures));
  }
}
