using FluentValidation.Results;
using Krakenar.Contracts;

namespace Krakenar.Web.Models.Errors;

public sealed record ValidationError : ErrorDto
{
  public ValidationError(IEnumerable<ValidationFailure> failures) : base("Validation", "Validation failed.")
  {
    Data["Failures"] = failures;
  }
}
