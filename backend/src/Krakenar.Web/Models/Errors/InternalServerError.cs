using Krakenar.Contracts;

namespace Krakenar.Web.Models.Errors;

public sealed record InternalServerError : ErrorDto
{
  public InternalServerError() : base("InternalServerError", "An unexpected error occurred.")
  {
  }
}
