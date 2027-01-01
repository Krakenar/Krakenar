using Krakenar.Contracts;

namespace Krakenar.Web.Models.Errors;

public sealed record RequestTimeoutError : ErrorDto
{
  public RequestTimeoutError() : base("RequestTimeout", "The request timed out.")
  {
  }
}
