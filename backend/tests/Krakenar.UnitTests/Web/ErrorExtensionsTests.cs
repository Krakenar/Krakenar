using FluentValidation;
using FluentValidation.Results;
using Krakenar.Contracts;
using Krakenar.Core;
using Krakenar.Web.Extensions;
using Krakenar.Web.Models.Errors;

namespace Krakenar.Web;

[Trait(Traits.Category, Categories.Unit)]
public class ErrorExtensionsTests
{
  [Fact(DisplayName = "ToError: it should map a validation exception to a validation error.")]
  public void Given_ValidationException_When_ToError_Then_ValidationError()
  {
    ValidationFailure failure = new("UniqueName", "The unique name is not valid.");
    ValidationException exception = new([failure]);

    ErrorDto error = exception.ToError();

    ValidationError validation = Assert.IsType<ValidationError>(error);
    Assert.Equal("Validation", validation.Code);
    Assert.Equal("Validation failed.", validation.Message);
    IEnumerable<ValidationFailure> failures = Assert.IsAssignableFrom<IEnumerable<ValidationFailure>>(validation.Data["Failures"]);
    Assert.Same(failure, Assert.Single(failures));
  }

  [Fact(DisplayName = "ToError: it should copy the exception message and data.")]
  public void Given_NotFoundException_When_ToError_Then_MessageAndDataCopied()
  {
    EntityNotFoundException exception = new(realmId: null, "Realm", "missing", "Id");

    ErrorDto error = exception.ToError();

    Assert.Equal("EntityNotFound", error.Code);
    Assert.Equal(exception.Message, error.Message);
    Assert.Equal("Realm", error.Data["EntityType"]);
    Assert.Equal("missing", error.Data["AttemptedValue"]);
    Assert.Equal("Id", error.Data["PropertyName"]);
  }
}
