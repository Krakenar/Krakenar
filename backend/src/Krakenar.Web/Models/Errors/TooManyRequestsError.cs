using Krakenar.Contracts;

namespace Krakenar.Web.Models.Errors;

public sealed record TooManyRequestsError : ErrorDto
{
  public TooManyRequestsError() : base("TooManyRequests", "The request rate limit was exceeded.")
  {
  }
}
